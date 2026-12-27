# Camp Square Concepts — reference captures, prompts and build brief

> Read when generating or judging an artwork of the camp's square (Q1–Q7), or before building its stage, flags, inner gate
> and east wall. Art rules these prompts follow: `Art/ART_DIRECTION.md`; camp rules: `CLAUDE.md` (this folder); the gates it
> matches: `GATES_CONCEPTS.md`; the ground: `GROUND_CONCEPTS.md`. Spec: `spec-area-1-camp-square`.

Before this pack the square (about x −9..14, z 4..31) was a mix of graybox and kit pieces: a kit floor on square posts, a pillory of
three boxes, seven flat red slabs, two kit gate sides over graybox leaves with a box for a guard hut, and a run of kit log
walls towards the East Court. It weighed about 2.2 million triangles at full detail, more than most of the camp's built sites together.

---

## The place

- **Who built it.** The Company, first of all, before the huts. The stage is where the Warden speaks and where people are
  punished, so it is solid, square and kept in repair. Nobody loves it enough to make it handsome.
- **The stage.** A plank deck at chest height on log posts, boarded in below. Broad steps face the inner gate: the Warden comes from
  there, not from the huts. The pillory stands in the middle, the chain post at its side. Four torch baskets burn at night.
- **The flags.** Dark-red wool on rough poles, placed so that one is always in sight. They have hung through every winter.
- **The inner gate.** The line between the workers and the Company; everyone walks through it each morning. It is the best timber
  gate in the camp, and it stands open all day, because the Warden stands in it. A guard's shelter and a fire
  basket stand on the Company's side: the guards keep warm, the workers don't.
- **The east wall.** Put up later by the workers, from offcuts, so that the East Court has its own yard. Lower and rougher than the
  palisade. Goods that wait for a carrier stand along it: a handcart with a covered load, crates, barrels, firewood.
- **Nobody lingers here.** No seats and no workers' fire in the square itself; the paths go round it.

## What the artworks should settle

1. **The stage's sides:** closed with upright boards, or open between the posts.
2. **The pillory:** a frame of two posts with holed boards, and how worn.
3. **The rail:** log rail on the two far sides only, or none.
4. **The banners:** how torn, how they hang, how dark the red is.
5. **The gate's leaves:** thick planks with iron straps (the Company's gates), or lashed logs (the dock gate).
6. **The gate's top:** pointed logs on the lintel, level with the palisade.
7. **The east wall:** how much rougher than the palisade before it looks broken.
8. **The goods:** how many before the way into the East Court feels blocked.
9. **Night:** four baskets on the stage and one torch at the gate, or fewer.
10. **The ground:** how wide the bare ring round the stage is, and where the cobbles end.

---

## How to generate

1. Give the tool the capture as the **input image** (`Artworks/Starting area/Camp/Square/refs/<name> ref.png`, 1920 × 1080).
2. Paste the view's prompt below: each is complete. Unlike `GATES_CONCEPTS.md`, each names only the placeholders
   its own capture shows, because a shared list made the gates' artworks paint objects that were not there.
3. Save the result beside the `refs` folder under the name given (`Artworks/Starting area/Camp/Square/`), as a real PNG.
4. Generate **Q1 first** and judge it: it sets the look. Then give the accepted Q1 as a second image to the others, and add to the end
   of the prompt's second line:
   `The second image is a material and construction reference only: copy its wood, iron, cloth and details, never its camera or layout; do not copy its white shape and its yellow cylinder.`
   (in the second line, write "Edit the first input image"; the accepted Q1 kept two flat placeholders: the cart's load and the barrels).
5. **Q7** is the night view; its prompt already has the night light.
6. Fill the verdict log at the end.

| Placeholder | Stands for |
|-------------|-----------|
| Light orange-brown poles, posts and slabs | The stage's posts, rail, pillory, chain post and banner pole; the gate's posts, lintel, pointed logs, leaves and drop bar; the east wall's logs; the shelter's posts and spears; the firewood's stakes |
| Mid-brown slabs and cylinders | The stage's deck, steps and side boards; the shelter's walls and bench; the firewood |
| Grey-brown slab | The guard's shelter roof |
| Grey boxes | Fender stones at the gate's posts |
| Dark brown boxes | Plank crates |
| Pale yellow cylinders | Barrels |
| Off-white shape | The cart's covered load (the cart itself is a finished prop) |
| Dark-red sheets | Banners |
| Yellow boxes | Torch baskets on the stage and the gate, the guard's fire basket |
| Black shapes | The pillory's holes, the ring and chain, the fire basket's legs |

NPCs are hidden in the captures.

---

## Views

### Q1 — The square from the arrival lane (the look-setting view)

How a new worker first sees it, along the arrival escort.
Input: `refs/Q1 square from the arrival lane ref.png`. Save as `Q1 square from the arrival lane.png`.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Photorealistic surfaces with natural soft shading: no drawn contour lines, no ink lines, no comic or cel-shaded look.
Edit the input image: keep exactly the same framing, camera height, perspective and proportions, so that the result could be laid over the input and every edge would match. Repaint the surfaces only; ignore the hard cast shadows of the input. The tall walls of upright sharpened logs, the wooden huts, the canteen, the signpost, the flagpoles, the stone fort and the cobbled road are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder and sheet is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No flat single-coloured surface may remain in the result. Do not add, move or remove buildings, and add no object where the input shows none.
View at eye level from the lane that comes in from the arrival gate, looking south-east across the camp's square. In the middle a low square wooden stage as high as a man's chest: a plank deck on log posts with boarded sides, a log rail along its far sides, a torch basket on each corner post. On it stand a pillory of two posts with holed boards, a separate thick post with an iron ring and chain, and behind them a tall pole with a dark-red banner. The signpost stands at the stage's left corner. Four more banners hang from tall poles round the square. Behind the stage on the left runs a low rough log wall; on the right the camp's inner gate stands open in the tall palisade, and the stone fort tower rises beyond it. On the right edge, the canteen's shed and tables. The ground is trampled earth, worn bare round the stage, with grass tufts at the stage's foot.
The flat mid-brown slabs of the stage are its deck of wide weathered planks with ragged ends and a few newer boards, the steps' treads, and a skirt of rough boards closing its sides, muddy at the foot. The light orange-brown poles and boards on it are its corner posts and rail of round logs of dark weathered pine with the bark stripped, cracked along the grain, lashed with tarred rope, and a pillory of thick dark planks worn smooth round the holes. The small black boxes on the single post are an iron ring and a short rusty chain. The light orange-brown fence is a lower wall of uneven split logs with the bark half gone, no two the same height, tied to two thin cross poles with rope: rougher and poorer than the tall palisade behind it. The dark brown boxes are plain plank crates with rope handles. The mid-brown cylinders are a stack of split firewood between two stakes. The off-white shape on the cart is a load under a dirty sackcloth sheet tied down with rope. The pale yellow cylinders are weathered barrels with iron hoops. The light orange-brown gateway is two heavy posts and a lintel of round logs of dark weathered pine with the bark stripped, cracked along the grain, lashed with tarred rope, with a row of upright pointed logs on the lintel; its slabs are leaves of thick upright planks on cross beams with iron straps and nail heads, darker and muddy at the foot. The grey boxes are rough grey fender stones, scraped by cart wheels. The dark-red sheets are plain faded dark-red banners of coarse wool, frayed at the foot, stitched and stained by rain, hanging in soft folds. The yellow boxes are black iron torch baskets full of charred wood, unlit.
Ground materials. The road's old cobbles stay where they are: uneven grey stones sunk in mud, with moss between them. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Where ground meets a wall or a post, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: earth browns, mud grey-browns, olive and straw grass, stone grays, weathered wood, faded dark red; no saturated colors, no glow.
No new paving, no stone stairs, no masonry, no arches, no crenellations on wooden walls, no heraldry on the banners, no painted signs that the input does not show, no fresh or new-looking timber, no lush green, no snow, no fire, no lit torches, no smoke, no fog, no light rays, no animals, no people, no blood, no gallows, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

### Q2 — The stage from the gate road

What the workers see each evening as they come back.
Input: `refs/Q2 stage from the gate road ref.png`. Save as `Q2 stage from the gate road.png`.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Photorealistic surfaces with natural soft shading: no drawn contour lines, no ink lines, no comic or cel-shaded look.
Edit the input image: keep exactly the same framing, camera height, perspective and proportions, so that the result could be laid over the input and every edge would match. Repaint the surfaces only; ignore the hard cast shadows of the input. The tall walls of upright sharpened logs, the wooden huts, the canteen, the signpost, the flagpoles, the stone fort and the cobbled road are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder and sheet is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No flat single-coloured surface may remain in the result. Do not add, move or remove buildings, and add no object where the input shows none.
View at eye level from just inside the inner gate, looking north along the edge of the cobbled road at the front of the wooden stage. Four broad plank steps between two sloping beams lead up to the deck. In the middle of the deck the pillory: two posts holding two thick boards with a large hole between two small ones. Behind it a tall pole with a crossbar and a hanging dark-red banner; on the deck, at its left, one plain thick post, flat on top, with an iron ring and a short chain hanging straight down against it; a low log rail along the back and the right side; a torch basket on each of the four corner posts. Two banners on tall poles stand at the left and right edges. Behind the stage, the worker huts, the signpost and the warehouse stay as they are; at the right edge a cart with a covered load. The earth in front of the steps is trodden smooth.
The flat mid-brown slabs of the stage are its deck of wide weathered planks with ragged ends and a few newer boards, the steps' treads, and a skirt of rough boards closing its sides, muddy at the foot. The light orange-brown poles and boards on it are its corner posts and rail of round logs of dark weathered pine with the bark stripped, cracked along the grain, lashed with tarred rope, and a pillory of thick dark planks worn smooth round the holes. The small black boxes on the single post are an iron ring and a short rusty chain. The off-white shape on the cart is a load under a dirty sackcloth sheet tied down with rope. The dark-red sheets are plain faded dark-red banners of coarse wool, frayed at the foot, stitched and stained by rain, hanging in soft folds. The yellow boxes are black iron torch baskets full of charred wood, unlit.
Ground materials. The road's old cobbles stay where they are: uneven grey stones sunk in mud, with moss between them. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Where ground meets a wall or a post, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: earth browns, mud grey-browns, olive and straw grass, stone grays, weathered wood, faded dark red; no saturated colors, no glow.
No new paving, no stone stairs, no masonry, no arches, no crenellations on wooden walls, no heraldry on the banners, no painted signs that the input does not show, no fresh or new-looking timber, no lush green, no snow, no fire, no lit torches, no smoke, no fog, no light rays, no animals, no people, no blood, no gallows, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

### Q3 — The inner gate from the square

The gate the user asked for, seen from the workers' side, with the fort above (sightline S6).
Input: `refs/Q3 inner gate from the square ref.png`. Save as `Q3 inner gate from the square.png`.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Photorealistic surfaces with natural soft shading: no drawn contour lines, no ink lines, no comic or cel-shaded look.
Edit the input image: keep exactly the same framing, camera height, perspective and proportions, so that the result could be laid over the input and every edge would match. Repaint the surfaces only; ignore the hard cast shadows of the input. The tall walls of upright sharpened logs, the wooden huts, the canteen, the signpost, the flagpoles, the stone fort and the cobbled road are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder and sheet is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No flat single-coloured surface may remain in the result. Do not add, move or remove buildings, and add no object where the input shows none.
View at eye level from the front of the stage, looking south down the cobbled road at the inner gate in the tall palisade. Two heavy log posts, each doubled by a thinner one, carry a thick log lintel with a row of upright pointed logs standing on top of it, level with the top of the palisade; the opening under the lintel is empty. The two leaves stand open on the far side; the right one shows its face of planks, cross beams and iron straps. Fender stones lie at the foot of both posts. One torch basket is fixed to the right post. A dark-red banner hangs from a tall pole on each side of the gate. Through the gate the cobbled road goes on to the Company's yard, its timber houses and the foot of the stone fort tower, whose top rises clear above the gate. On the left edge, the end of a low rough log wall; on the right, the canteen's shed and tables.
The light orange-brown gateway is two heavy posts and a lintel of round logs of dark weathered pine with the bark stripped, cracked along the grain, lashed with tarred rope, with a row of upright pointed logs on the lintel; its slabs are leaves of thick upright planks on cross beams with iron straps and nail heads, darker and muddy at the foot. The grey boxes are rough grey fender stones, scraped by cart wheels. The light orange-brown fence is a lower wall of uneven split logs with the bark half gone, no two the same height, tied to two thin cross poles with rope: rougher and poorer than the tall palisade behind it. The dark-red sheets are plain faded dark-red banners of coarse wool, frayed at the foot, stitched and stained by rain, hanging in soft folds. The yellow boxes are black iron torch baskets full of charred wood, unlit.
Ground materials. The road's old cobbles stay where they are: uneven grey stones sunk in mud, with moss between them. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Where ground meets a wall or a post, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: earth browns, mud grey-browns, olive and straw grass, stone grays, weathered wood, faded dark red; no saturated colors, no glow.
No new paving, no stone stairs, no masonry, no arches, no crenellations on wooden walls, no heraldry on the banners, no painted signs that the input does not show, no fresh or new-looking timber, no lush green, no snow, no fire, no lit torches, no smoke, no fog, no light rays, no animals, no people, no blood, no gallows, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

### Q4 — The inner gate from the Company side

The guard's shelter, and the stage framed by the gate.
Input: `refs/Q4 inner gate from the Company side ref.png`. Save as `Q4 inner gate from the Company side.png`.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Photorealistic surfaces with natural soft shading: no drawn contour lines, no ink lines, no comic or cel-shaded look.
Edit the input image: keep exactly the same framing, camera height, perspective and proportions, so that the result could be laid over the input and every edge would match. Repaint the surfaces only; ignore the hard cast shadows of the input. The tall walls of upright sharpened logs, the wooden huts, the canteen, the signpost, the flagpoles, the stone fort and the cobbled road are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder and sheet is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No flat single-coloured surface may remain in the result. Do not add, move or remove buildings, and add no object where the input shows none.
View at eye level from the Company's yard, looking north up the cobbled road at the back of the inner gate in the tall palisade. Two heavy log posts carry a log lintel with a row of upright pointed logs on it. The two heavy plank leaves stand wide open toward the viewer, showing their cross beams and iron straps. On the left, behind the left leaf, a long squared drop bar leans on the ground along the wall. On the right, against the palisade, a small open guard's shelter with a lean-to roof, a bench and three spears, and in front of it an iron fire basket on three legs beside an old barrel. Through the gate, far down the road, the wooden stage with its steps, its pillory and its banner stands in the middle of the opening, with banners on poles round it. The road's cobbles are worn into two wheel tracks; bare earth on both sides.
The light orange-brown gateway is two heavy posts and a lintel of round logs of dark weathered pine with the bark stripped, cracked along the grain, lashed with tarred rope, with a row of upright pointed logs on the lintel; its slabs are leaves of thick upright planks on cross beams with iron straps and nail heads, darker and muddy at the foot. The grey boxes are rough grey fender stones, scraped by cart wheels. The mid-brown and grey-brown slabs on the right are a small open guard's shelter: plank walls, four log posts, a lean-to roof of split grey shingles, a plank bench, and three spears leaning in the corner. The long light orange-brown pole against the wall on the left is the gate's heavy drop bar. The mid-brown slabs are the stage's deck, steps and side boards of weathered planks; the light orange-brown poles on it are its log posts, rail, pillory and chain post. The dark-red sheets are plain faded dark-red banners of coarse wool, frayed at the foot, stitched and stained by rain, hanging in soft folds. The yellow boxes are black iron torch baskets full of charred wood, unlit.
Ground materials. The road's old cobbles stay where they are: uneven grey stones sunk in mud, with moss between them. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Where ground meets a wall or a post, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: earth browns, mud grey-browns, olive and straw grass, stone grays, weathered wood, faded dark red; no saturated colors, no glow.
No new paving, no stone stairs, no masonry, no arches, no crenellations on wooden walls, no heraldry on the banners, no painted signs that the input does not show, no fresh or new-looking timber, no lush green, no snow, no fire, no lit torches, no smoke, no fog, no light rays, no animals, no people, no blood, no gallows, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

### Q5 — The east wall and the waiting goods

The way into the East Court, and what waits beside it for a carrier.
Input: `refs/Q5 east wall and waiting goods ref.png`. Save as `Q5 east wall and waiting goods.png`.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Photorealistic surfaces with natural soft shading: no drawn contour lines, no ink lines, no comic or cel-shaded look.
Edit the input image: keep exactly the same framing, camera height, perspective and proportions, so that the result could be laid over the input and every edge would match. Repaint the surfaces only; ignore the hard cast shadows of the input. The tall walls of upright sharpened logs, the wooden huts, the canteen, the signpost, the flagpoles, the stone fort and the cobbled road are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder and sheet is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No flat single-coloured surface may remain in the result. Do not add, move or remove buildings, and add no object where the input shows none.
View at eye level from the road beside the stage, looking east at a low rough log wall with a wide gap in it: the way into a court of worker huts. Two taller round posts stand at the two ends of the gap. Left of the gap, in front of the wall, a two-wheeled handcart rests on its shafts with a load covered by a sheet, and beside it three plank crates, one on top of the other two. Right of the gap, a waist-high stack of split firewood between two stakes stands against the wall. In the gap, the tall pole with the cartwheel on top, the flagpole and the log huts of the court behind stay as they are. The cobbled road runs across the foreground; bare trodden earth leads from it through the gap, with grass at the wall's foot.
The light orange-brown fence is a lower wall of uneven split logs with the bark half gone, no two the same height, tied to two thin cross poles with rope: rougher and poorer than the tall palisade behind it. The dark brown boxes are plain plank crates with rope handles. The mid-brown cylinders are a stack of split firewood between two stakes. The off-white shape on the cart is a load under a dirty sackcloth sheet tied down with rope. The pale yellow cylinders are weathered barrels with iron hoops. The dark-red sheets are plain faded dark-red banners of coarse wool, frayed at the foot, stitched and stained by rain, hanging in soft folds.
Ground materials. The road's old cobbles stay where they are: uneven grey stones sunk in mud, with moss between them. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Where ground meets a wall or a post, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: earth browns, mud grey-browns, olive and straw grass, stone grays, weathered wood, faded dark red; no saturated colors, no glow.
No new paving, no stone stairs, no masonry, no arches, no crenellations on wooden walls, no heraldry on the banners, no painted signs that the input does not show, no fresh or new-looking timber, no lush green, no snow, no fire, no lit torches, no smoke, no fog, no light rays, no animals, no people, no blood, no gallows, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

### Q6 — The square from above

The layout, and how it reads from the high places round the camp.
Input: `refs/Q6 square from above ref.png`. Save as `Q6 square from above.png`.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Photorealistic surfaces with natural soft shading: no drawn contour lines, no ink lines, no comic or cel-shaded look.
Edit the input image: keep exactly the same framing, camera height, perspective and proportions, so that the result could be laid over the input and every edge would match. Repaint the surfaces only; ignore the hard cast shadows of the input. The tall walls of upright sharpened logs, the wooden huts, the canteen, the signpost, the flagpoles, the stone fort and the cobbled road are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder and sheet is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No flat single-coloured surface may remain in the result. Do not add, move or remove buildings, and add no object where the input shows none.
High view from above the canteen's roof, looking north-east over the whole square. In the middle the square wooden stage with its steps toward the viewer's right, its rail on the two far sides, the pillory, the chain post and the banner on its deck. The cobbled Company road curves past it from the open inner gate at the lower right to the huts at the top. At the lower right the gate in the tall palisade: a lintel with pointed logs, two plank leaves standing open on the far side, and the grey roof of a small guard's shelter behind the wall. Along the right of the road a low rough log wall with a gap in it; beside the gap a cart with a covered load, two barrels, plank crates and a stack of firewood. Five dark-red banners hang from tall poles round the square. The roofs all round, the lake and the pier at the top stay as they are. The ground round the stage is worn bare in a ring; the bare earth between the stage and the canteen, in the lower left, is empty.
The mid-brown slabs are the stage's deck, steps and side boards of weathered planks; the light orange-brown poles on it are its log posts, rail, pillory and chain post. The light orange-brown gateway is two heavy posts and a lintel of round logs of dark weathered pine with the bark stripped, cracked along the grain, lashed with tarred rope, with a row of upright pointed logs on the lintel; its slabs are leaves of thick upright planks on cross beams with iron straps and nail heads, darker and muddy at the foot. The light orange-brown fence is a lower wall of uneven split logs with the bark half gone, no two the same height, tied to two thin cross poles with rope: rougher and poorer than the tall palisade behind it. The dark brown boxes are plain plank crates with rope handles. The mid-brown cylinders are a stack of split firewood between two stakes. The off-white shape on the cart is a load under a dirty sackcloth sheet tied down with rope. The pale yellow cylinders are weathered barrels with iron hoops. The dark-red sheets are plain faded dark-red banners of coarse wool, frayed at the foot, stitched and stained by rain, hanging in soft folds. The yellow boxes are black iron torch baskets full of charred wood, unlit.
Ground materials. The road's old cobbles stay where they are: uneven grey stones sunk in mud, with moss between them. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Where ground meets a wall or a post, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: earth browns, mud grey-browns, olive and straw grass, stone grays, weathered wood, faded dark red; no saturated colors, no glow.
No new paving, no stone stairs, no masonry, no arches, no crenellations on wooden walls, no heraldry on the banners, no painted signs that the input does not show, no fresh or new-looking timber, no lush green, no snow, no fire, no lit torches, no smoke, no fog, no light rays, no animals, no people, no blood, no gallows, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

### Q7 — The square at night

How much light the square gets, and what stays dark.
Input: `refs/Q7 square at night ref.png`. Save as `Q7 square at night.png`.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Photorealistic surfaces with natural soft shading: no drawn contour lines, no ink lines, no comic or cel-shaded look.
Edit the input image: keep exactly the same framing, camera height, perspective and proportions, so that the result could be laid over the input and every edge would match. Repaint the surfaces only; ignore the hard cast shadows of the input. The tall walls of upright sharpened logs, the wooden huts, the canteen, the signpost, the flagpoles, the stone fort and the cobbled road are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder and sheet is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No flat single-coloured surface may remain in the result. Do not add, move or remove buildings, and add no object where the input shows none.
View at night from the road north of the stage, looking south at the inner gate. On the right, close, the corner of the wooden stage: its plank deck, its boarded side, a log rail between corner posts that each carry a burning torch basket, and the chain post at the edge. Down the road, the inner gate stands open in the tall dark palisade: two log posts and a lintel with a row of pointed logs, one small torch burning on the right-hand post, a dark-red banner on each side. The stone fort tower is a black shape against the night sky. On the left, a stack of firewood against a low rough log wall. The cobbles shine faintly near the lights; the rest of the road is dark.
The flat mid-brown slabs of the stage are its deck of wide weathered planks with ragged ends and a few newer boards, the steps' treads, and a skirt of rough boards closing its sides, muddy at the foot. The light orange-brown poles and boards on it are its corner posts and rail of round logs of dark weathered pine with the bark stripped, cracked along the grain, lashed with tarred rope, and a pillory of thick dark planks worn smooth round the holes. The light orange-brown gateway is two heavy posts and a lintel of round logs of dark weathered pine with the bark stripped, cracked along the grain, lashed with tarred rope, with a row of upright pointed logs on the lintel; its slabs are leaves of thick upright planks on cross beams with iron straps and nail heads, darker and muddy at the foot. The light orange-brown fence is a lower wall of uneven split logs with the bark half gone, no two the same height, tied to two thin cross poles with rope: rougher and poorer than the tall palisade behind it. The dark-red sheets are plain faded dark-red banners of coarse wool, frayed at the foot, stitched and stained by rain, hanging in soft folds.
Ground materials. The road's old cobbles stay where they are: uneven grey stones sunk in mud, with moss between them. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Where ground meets a wall or a post, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
Night, clear and cold, dim blue moonlight, deep shadows. A few small warm lights only: the iron torch baskets on the stage's corner posts and one torch on the gate's right-hand post. Their orange light falls on the deck, the rail and the gate's post and dies a few metres away. Muted palette: night blues, dark wood browns, mud grey-browns; no other light, no glow around objects.
No new paving, no stone stairs, no masonry, no arches, no crenellations on wooden walls, no heraldry on the banners, no painted signs that the input does not show, no fresh or new-looking timber, no lush green, no snow, no smoke, no fog, no light rays, no animals, no people, no blood, no gallows, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

---

## Build brief (facts the build keeps)

Measured in the scene on 2026-12-27 and on the shapes used for the captures (world x east, z north).

| Thing | Where | Size |
|-------|-------|------|
| Ground | y 0.5 in the square, 0.0 at the gate, −0.01 west of x −6 | The rise between them runs along z 12..20: seat every post on the ground |
| Stage deck | centre (−1.7, 24.05) | 6.1 × 6.1 m, top y 1.55, corner posts to y 2.6, rail at y 2.45 on the north and east sides |
| Steps | x −2.8..−0.6, z 19.75..21.05, south side | 2.2 m wide, four treads, each 0.21 m high |
| Pillory | (−1.65, 25.2) | 1.5 m between posts, holes at y 2.89 |
| Chain post | (−3.9, 24.6) | top y 3.7 |
| Banner on the stage | pole (−1.65, 26.5) | top y 5.2, cloth 0.95 × 1.45 m |
| Flags | (−5.5, 19), (−5.5, 31), (0.92, 32.23), (8.31, 19.29), (8.5, 25); at the gate (−4.8, 10.2), (4, 10.2) | poles as they stand; new cloth only |
| Inner gate | (0, 9), posts at x ±3.35 | clear width about 6 m, lintel's underside y 4.5, pointed logs to y 5.8 (the palisade's top is 5.9) |
| Leaves | hinged at the posts, open to the south | 3.1 × 3.8 m each |
| Guard's shelter | x 6.9..9.9, z 5.4..7.8 | open to the south and west, roof y 2.4..3.1 |
| Fire basket | (5.1, 7) | 1.3 m high |
| Drop bar | along the wall, x −9.2..−4.4, z 8.2 | 4.8 m |
| East wall, south part | (6.45, 9.5), (6.35, 12.2), (6.15, 15), (6.2, 16.8), (6.95, 17.5), (8.85, 17.55) | logs 2.35..2.95 m high |
| East wall, north part | (8.9, 21.95), (8.95, 24), (9.75, 25.8), (10.95, 27.5), (12.3, 29), (13.9, 30.2) | the same |
| Gateway to the East Court | x 8.9, z 17.75..21.8, a taller post at each end | keep the clear way of today |
| Goods | cart (6.93, 24.01) kept; crates (8.2, 22.7); barrels (8.75, 25.6), (8.3, 26.2); firewood x 6.8..8.6, z 17.85..18.55 | crates 0.6..0.75 m |

Constraints:

- **The arrival scene:** `WardenStageSpot` (1.2, 23.6), `TamStageSpot` (−0.1, 24.8), `WatchSpot` (−9.5, 25) and both escort lanes stay clear. Today
  the whole deck is walkable (measured); keep it so.
- **The Warden's day place** (−3, 12) stays clear, and so do the evening talkers' spots (−1.5, 13) and (−0.2, 14.2), and the night patrol's
  `WP_2_Square` (−4, 22) on the deck. The chain post stands 2.6 m from it.
- **Views kept:** S2 (square to arrival gate) and S6 (square to fort tower).
- **No way over the palisade:** the shelter's roof (y 2.4..3.1) is within reach of a jump from the barrel beside it; the palisade above it is 5.9 m.
  Check that the player can't get over, and solve it with what is visible (no unseen collider).
- **The leaves lie in the Company road's lane when open:** they stand along z, at x ±3.4, outside the cart ruts.
- **Owners.** The graybox stage, flags and gate come back with every Sites run (`BuildCampCentre`, `BuildInnerGate`): Sites must leave out what the
  build replaces. `Camp/CampCentre/StageKit`, `Camp/InnerFence` and the pieces of `Camp/WallRun` are hand-owned and go; keep the
  `Camp/WallRun` root, which the East Court's place command needs.
- **What follows the build:** the East Court's painted wheel (`east-court-gateway` in `camp-marks.json`, then on `SM_Wall_A (3)`), the stage's torch fires
  (`FireEffectBuilder.STAGE_TORCHES`), the finish models on the flags and the pillory (`CampSmallSites`).
- **Budget:** 40,000 triangles for all of it.

**Ground brief** (data in `camp-ground.json`, laid after the build):

- No zone covers the middle of the square today (`canteen-yard` ends at x −4.5, `starting-corner` starts at z 26, `east-court` at x 8.5): a new
  packed zone about x −5..8.5, z 10..26, that leaves the cobbled road as it is painted.
- Worn lines: a bare ring round the stage along the existing `stage-ring` prints, and one from the road to the steps' foot (−1.7, 19.4). `yard-spine` and
  `east-court-gate` stay.
- Wet: along the foot of the stage's west side and in front of the drop bar. Stony: the gateway of the inner gate.
- Grass at the stage's skirt except in front of the steps, along both sides of the east wall, and at the flagpoles' feet.
- Clutter: bark and chips at the firewood, straw at the cart and the crates, ash and charcoal round the fire basket.
- Decals: `camp-cart-way` and `stage-ring` stay as they are; boot prints on the steps' line.

---

## As built (2026-12-27; captures accepted by the user the same day)

Captures in Play at 11:00 and 23:00: `Artworks/Starting area/Camp/Square/built/`. Prefab `Prefabs/World/CampSquare/CampSquare.prefab`, 37 pieces, 34,591 triangles; pipeline and contract: that folder's `CLAUDE.md`. Against the brief:

- The flags' poles are part of the new pieces (same places, same heights), so pole and cloth move together.
- The east rail runs just outside the deck (the Warden stands 0.35 m from the edge), the north rail inside its posts (the signpost stands behind it).
- Crates at (8.2, 22.28), (8.2, 22.96) and on top (8.16, 22.6), clear of the cart; four more under the sheet, at the cart's open end.
- The barrel with the spears stands west of the shelter, at (6.12, 5.95). The gate's points end between y 5.72 and 5.9.
- The wall's first north stretch carries a flat board for the East Court's painted wheel.
- A trial bake over the square with these pieces: the deck, both stage spots, the shelter, the East Court and the north lane are all reached from the gate road.
- **Ground** (`camp-ground.json`, everything `square-*`, zones `camp-square`, `inner-gate`, `inner-gate-guard`): the cobbled road is kept as
  painted (`keepCobble`); bare ring round the stage, bare way to the steps, wet along the stage's west side and before the drop bar, stony
  gateway; worn earth before the cart, crates and firewood; litter at the firewood
  and the guard's basket. No straw at the cart: on bare earth the kit's straw piece reads as a flat sheet. The brief's boot prints on the steps' line are left out: the camp's
  325 decals are all used, the last one by the ash under that basket.
- **Arrival scene** played through in Play: Warden and Fabien fight on the deck in plain sight of `WatchSpot`, the escort passes, the hut briefing ends it.
- No way over the palisade: a jump rises 1.3 m, so from the shelter's roof (3.1) it ends 1.5 m under the points.

---

## Verdict log

"Kept?" is the user's call.

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|---------------------------------------|
| Q1 | 2026-12-27 | yes | **Carry:** ragged deck planks, corner posts with rope and tall iron baskets, chain post, dark pillory, torn banners, low wall. **Ignore:** flat barrels and cart load (its prompt did not name them). The skirt came out in horizontal boards. |
| Q2 | 2026-12-27 | yes | 2nd try. **Carry:** open steps between two beams, skirt of upright boards with one newer board, chain post flat on top, bare earth before the steps. **Ignore:** a second chain hanging from the rail. |
| Q3 | 2026-12-27 | yes | 2nd try. **Carry:** two lashed lintel logs, pointed logs, leaf with iron straps, fender stones. **Ignore:** the spiked barriers in the left corner (painted twice), a basket on the left post, their yellow bands. |
| Q4 | 2026-12-27 | yes | 2nd try (the 1st was drawn with ink lines). **Carry:** all of it: leaves with three straps, shelter, fire basket, drop bar, grass at the wall's foot. **Ignore:** two blue-dark smudges by the stage. |
| Q5 | 2026-12-27 | yes | **Carry:** wall of split logs, some with bark, one cross pole tied with rope, covered cart, crates with rope handles, firewood. **Ignore:** the barrels' yellow paint. **Differs from:** the wall is paler and newer than Q1's. |
| Q6 | 2026-12-27 | yes | 2nd try. **Carry:** the leaves' straps, the shelter's roof, the banners, the overall layout. **Ignore:** baskets standing on the ground, extra crates, barrels and firewood round the stage, the grey blocks. |
| Q7 | 2026-12-27 | yes | **Carry:** how far the light reaches, rail and post lashings, the dark road. **Ignore:** a second torch on the gate's left post; the pillory stands where the chain post should. **Differs from:** pointed logs cut flat. |

**Decided (2026-12-27):** the look is accepted, with the skirt in upright boards (Q2) and the east wall in Q5's split logs, in Q1's darker tone.

Generated on Tripo Studio (Nano Banana Pro, 16:9): 11 images, 220 credits, retries of Q2, Q3, Q4 and Q6. The prompts above already hold what the retries
corrected, so they are not word for word the ones sent.
