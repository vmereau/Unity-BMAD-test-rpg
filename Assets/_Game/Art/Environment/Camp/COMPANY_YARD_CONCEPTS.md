# Company Yard Concepts — reference captures, prompts and build brief

> Read when generating or judging an artwork of the Company yard (E1–E7), or before building its muster ground, tailor, convoy shed
> or rocks. Art rules these prompts follow: `Art/ART_DIRECTION.md`; camp rules: `CLAUDE.md` (this folder); the square and gate beside it:
> `SQUARE_CONCEPTS.md`; the ground: `GROUND_CONCEPTS.md`. Spec: `spec-area-1-company-yard`.

Built on 2026-12-29: see *As built*.

Before this pack the yard (x −4.5..20, z −20..7, outside the inner gate) was an empty field with two small stones and three healing plants. Every road
of the Company's side crosses it: gate, store, tavern, garrison, fort, quarry.

---

## The place

- **The muster ground.** The gangs are counted here each morning, on the Company's side of the gate, before the quarry road. The old cobbled Company road
  crosses it, and beside the road it is only mud and earth worn flat by feet. Its middle stays empty so that a cart can turn. The board hangs one peg
  per man, a group per gang (it carried the five districts' marks until the user had them removed).
- **The well.** Dug for the oxen, used by the workers on their way out and back. The one thing in the yard that people stop at.
- **The tailor.** A man who has paid his debt and stayed. He built his house from what the Company sold him and what it threw away, and he repairs it: small,
  patched, tight. He works at the window for the light. He sleeps above the shop. His cloth dries behind the house.
- **The convoy shed.** Low, cheap, the Company's. The last wagon was loaded when the pass was shut, and it has stood here since, with its carter.
- **The rocks.** What came down from the fort's cliff was pushed against its foot and left to the bracken. They lie along the cliff and the keep's wall, so
  the yard stays open right up to the fort (moved there at the user's request, 2026-12-29). Behind them the slope at the keep's foot is bare rock, the same
  slabs as the rest of the fort's cliff.

## What the artworks should settle

1. **The tailor's walls and roof:** how patched before the house looks poor rather than cared for.
2. **The window:** a counter that folds down with an awning above it, or plain side shutters.
3. **The cloth:** how many pieces, and whether one dull colour among the undyed ones is right.
4. **The board:** painted marks or carved ones, and how the pegs hang.
5. **The well:** with its small roof or open.
6. **The shed's roof:** shingles, long boards, or both.
7. **The wagon:** how long it seems to have stood.
8. **The rocks:** how much bracken and bramble, and whether the trunk and the stump help.
9. **The ground:** how sharply the worn earth stands out from the grass, and how many puddles.
10. **Night:** two lanterns, or one more at the well.

---

## How to generate

1. Give the tool the capture as the **input image** (`Artworks/Starting area/Camp/Company yard/refs/<name> ref.png`, 1920 × 1080).
2. Paste the view's prompt below: each is complete and names only what its own capture shows.
3. Save the result beside the `refs` folder under the name given (`Artworks/Starting area/Camp/Company yard/`), as a real PNG.
4. **E1 was generated first**, from its capture alone, and kept by the user: it sets the look. The others get two images, their capture first and the kept
   `E1 yard from the inner gate.png` second; their prompts already say how to use each, and what not to copy from E1.
5. **E6** is an interior and **E7** the night view: their prompts already have their own light.
6. Fill the verdict log at the end.

| Placeholder | Stands for |
|-------------|-----------|
| Mid-brown slabs | Board walls, floors, the muster board, the wagon's body, the bunk |
| Light orange-brown poles and slabs | Posts, beams, shutters, tenter frames, windlass, ladder, loom; the trunk and the stump by the rocks |
| Grey-brown slabs | Roofs of split shingles |
| Grey boxes and cylinders | Fieldstone: the well, the house's sill and chimney, wheel chocks |
| Off-white shapes and sheets | Cloth on the frames and the loom, the coat, the wagon's covered load, the blanket |
| Dark brown boxes and discs | Plank crates; the wagon's wheels |
| Pale yellow cylinders | The tailor's rinsing tub, barrels in the shed |
| Dull green balls | Bracken, nettles, brambles |
| Yellow boxes | Lanterns |
| Black shapes | The shears sign and its arm, the marks on the muster board |

The rocks in the captures are the scene's own rock models: finished, not placeholders. NPCs are hidden.

---

## Views

### E1 — The yard from the inner gate (the look-setting view)

What a worker sees each morning when he walks out through the gate to be counted.
Input: `refs/E1 yard from the inner gate ref.png`. Save as `E1 yard from the inner gate.png`.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Photorealistic surfaces with natural soft shading: no drawn contour lines, no ink lines, no comic or cel-shaded look.
Edit the input image: keep exactly the same framing, camera height, perspective and proportions, so that the result could be laid over the input and every edge would match. Repaint the surfaces only; ignore the hard cast shadows of the input. The open plank gate leaf at the left edge, the stone fort with its walls, crane and bridge, the cliff, the grey rocks, the distant log wall and the cobbled road are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder, ball and sheet is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No flat single-coloured surface may remain in the result. Do not add, move or remove buildings, and add no object where the input shows none.
View at eye level from the inner gate, looking south-east across an open yard. In front, left of the middle, a broad board on two posts under a narrow roof stands beside the cobbled road and faces it. Behind it, half hidden, a small steep-roofed timber house with a stone chimney; between them, at the edge of the road, a round well with a little roof and a trough. At the left, partly behind the gate leaf, the end of a low open cart shed with a covered load under it. On the right, far across the open ground, a low band of grey rocks and bracken lies against the foot of the fort's wall and cliff, with an old stump and a fallen trunk. The old cobbled road runs from the foreground across the yard and bends away toward the cliff; right of it lies a wide open field of trodden mud with a shallow puddle, bare earth round the board and the well, and a strip of thin grass before the rocks. The whole yard up to the fort is empty.
The upright mid-brown slab on two orange-brown posts is the muster board: thick weathered planks under a narrow shingle cap, with a few rows of short wooden pegs in its lower half, some missing. The five black squares at its top are five simple marks painted straight on the boards in worn chalky white: a shirt, a crossed stroke, a ladder, a cartwheel, a scraped patch. The grey ring is a workers' well: a low round wall of rough fieldstone, its rim worn smooth by ropes, with two rough posts, a log windlass with a crank and rope, a small roof of split grey shingles, a wooden bucket on the rim, and a short hollowed-log trough beside it. The mid-brown walls with orange-brown posts are a small one-and-a-half-storey timber house: weathered boards of different widths, patched with odd pieces but tight and cared for, log corner posts, on a low sill of fieldstone, with a rough stone chimney. The grey-brown slabs are its steep roof of split grey shingles, some replaced, some mossy. The orange-brown slabs at the wide window are its shutters: the lower one folds down into a counter, the upper one is propped open as an awning. The black shape on the bracket is a trade sign: a pair of large iron tailor's shears hanging from an iron arm. The orange-brown posts, the grey-brown sloping slab and the low mid-brown wall at the left are the end of a low open cart shed: heavy rough posts, a single-slope roof of split grey shingles, half-height boarded sides. The off-white shape under it is a wagon's load under a sheet of dirty sackcloth tied down with rope. The green shapes at the rocks' feet are clumps of bracken gone rust and olive, nettles and brambles. The long orange-brown cylinder lying on the ground is a fallen grey trunk without bark, a little sunk in the earth, and the short orange-brown cylinder is an old axe-cut stump. The yellow boxes are plain iron lanterns, unlit.
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs. The road's old cobbles stay where the input shows them: uneven grey stones sunk in mud.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: earth browns, mud grey-browns, olive and straw grass, stone grays, weathered wood, undyed wool; no saturated colors, no glow.
No new paving, no stone stairs, no arches, no crenellations on wooden walls, no banners, no painted lettering, no fresh or new-looking timber, no lush green, no flower beds, no snow, no fire, no lit lanterns, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

### E2 — The tailor's house and cloth yard

The one house in the camp that somebody looks after because it is his.
Input: `refs/E2 tailor ref.png`. Save as `E2 tailor.png`.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Photorealistic surfaces with natural soft shading: no drawn contour lines, no ink lines, no comic or cel-shaded look.
Edit the first input image: keep exactly the same framing, camera height, perspective and proportions, so that the result could be laid over the first image and every edge would match. Repaint the surfaces only; ignore the hard cast shadows of the first image. The cobbled road, the stacked stone blocks, the cliff on the right, the ruins on the hill and the distant log buildings and walls are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder, ball and sheet is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No flat single-coloured surface may remain in the result. Do not add, move or remove buildings, and add no object where the first image shows none. The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout. In the second image only, do not copy: the tall grass in the foreground, the barrel against the house, the bare mossy slope behind the rocks.
View at eye level from the cobbled road, looking east at the gable end of a small steep-roofed timber house. In the gable end, on the left an open door with a flat stone step; on the right a wide window whose lower shutter is folded down as a counter and whose upper shutter is propped open; between them an iron arm carries a hanging pair of shears; above, a small shuttered loft window. Through the window the dim workshop shows: a ladder, a stone chimney, a folded cloth on a table. On the right of the house a tall tub, and behind it two frames of stretched cloth facing the viewer. At the left edge, the front of a low cart shed with a loaded wagon. A worn line of earth runs from the counter to the road; grass and nettles stand at the house's foot, short grass under the cloth.
The mid-brown walls with orange-brown posts are a small one-and-a-half-storey timber house: weathered boards of different widths, patched with odd pieces but tight and cared for, log corner posts, on a low sill of fieldstone, with a rough stone chimney. The grey-brown slabs are its steep roof of split grey shingles, some replaced, some mossy. The orange-brown slabs at the wide window are its shutters: the lower one folds down into a counter, the upper one is propped open as an awning. The black shape on the bracket is a trade sign: a pair of large iron tailor's shears hanging from an iron arm. The off-white sheets between orange-brown posts are lengths of coarse undyed wool cloth stretched on tenter frames of peeled poles, held along the edges by small hooks, damp and slightly sagging, one of them dull rust-brown. The pale yellow cylinder is a tall rinsing tub of weathered staves with iron hoops. The orange-brown posts, the grey-brown sloping slab and the low mid-brown wall at the left are the end of a low open cart shed: heavy rough posts, a single-slope roof of split grey shingles, half-height boarded sides. The off-white shape under it is a wagon's load under a sheet of dirty sackcloth tied down with rope. The yellow boxes are plain iron lanterns, unlit.
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs. The road's old cobbles stay where the input shows them: uneven grey stones sunk in mud.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: earth browns, mud grey-browns, olive and straw grass, stone grays, weathered wood, undyed wool; no saturated colors, no glow.
No new paving, no stone stairs, no arches, no crenellations on wooden walls, no banners, no painted lettering, no fresh or new-looking timber, no lush green, no flower beds, no snow, no fire, no lit lanterns, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

### E3 — The convoy shed from the quarry road

A loaded wagon with nowhere to go: the pass is shut.
Input: `refs/E3 convoy shed ref.png`. Save as `E3 convoy shed.png`.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Photorealistic surfaces with natural soft shading: no drawn contour lines, no ink lines, no comic or cel-shaded look.
Edit the first input image: keep exactly the same framing, camera height, perspective and proportions, so that the result could be laid over the first image and every edge would match. Repaint the surfaces only; ignore the hard cast shadows of the first image. The tall wall of upright sharpened logs, the small shingle-roofed guard's shelter at the left edge and the row of log huts on the right are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder, ball and sheet is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No flat single-coloured surface may remain in the result. Do not add, move or remove buildings, and add no object where the first image shows none. The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout. In the second image only, do not copy: the tall grass in the foreground, the barrel against the house, the bare mossy slope behind the rocks.
View at eye level from the quarry road, looking north-east at a low open shed that stands with its back to the tall log wall. Under its roof a loaded four-wheeled wagon fills the middle and the right; at the left end a plank bunk with a blanket; at the right end three plank crates. One unlit lantern hangs from the front beam. The road in the foreground is packed earth with two old cart ruts; the ruts that turn off into the shed are dry and grown over with thin grass. Scattered straw lies round the wagon.
The orange-brown posts with a grey-brown sloping slab are a low open cart shed: heavy rough posts, a single-slope roof of split grey shingles and long boards, a back wall of upright planks and half-height boarded ends. The mid-brown box on dark wheels is a heavy four-wheeled freight wagon that has not moved for weeks: plank sides, iron-rimmed spoked wheels sunk a little in the earth and chocked with stones, its draw pole resting on a block. The off-white shape on it is its load under a sheet of dirty sackcloth tied down with rope, dusty, with dead leaves in the folds. The low mid-brown box in the shed's left end is a plain plank bunk with a straw sack and a grey wool blanket. The dark brown boxes are plain plank crates with rope handles. The yellow boxes are plain iron lanterns, unlit.
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: earth browns, mud grey-browns, olive and straw grass, stone grays, weathered wood, undyed wool; no saturated colors, no glow.
No new paving, no stone stairs, no arches, no crenellations on wooden walls, no banners, no painted lettering, no fresh or new-looking timber, no lush green, no flower beds, no snow, no fire, no lit lanterns, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

### E4 — The rocks at the fort's foot

What fell from the cliff was pushed against the wall and left there.
Input: `refs/E4 rocks ref.png`. Save as `E4 rocks.png`.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Photorealistic surfaces with natural soft shading: no drawn contour lines, no ink lines, no comic or cel-shaded look.
Edit the first input image: keep exactly the same framing, camera height, perspective and proportions, so that the result could be laid over the first image and every edge would match. Repaint the surfaces only; ignore the hard cast shadows of the first image. The stone fort and its great wall, the cliff, the large brown and grey rocks that clad the cliff and the slope at the foot of the wall, the crane and its treadwheel, the bridge, the grass on the cliff, the two loose stones in the foreground, the cobbled road on the left and the log gate and buildings on the right are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder, ball and sheet is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No flat single-coloured surface may remain in the result. Do not add, move or remove buildings, and add no object where the first image shows none. The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout. In the second image only, do not copy: the tall grass in the foreground, the barrel against the house, the bare mossy slope behind the rocks.
View at eye level from the middle of the yard, looking south across open ground at the foot of a fort. The yard is empty from the foreground to the wall. The slope at the foot of the great wall is a rough rock face of large broken slabs, the same rock as the cliff beside it, with moss only in its cracks. Along the foot of that rock face and of the cliff runs a low broken band of fallen stones and rough plants: grey stones of different sizes, none higher than a man's waist, half sunk in the ground, with bracken, nettles and brambles filling the gaps between them; an old stump near the middle and a fallen trunk lying along the wall's foot on the right. Nothing here is built. In front of the band a strip of thin olive and straw grass with small stones fades into the yard. The yard itself is bare packed earth in the foreground and trodden mud with two shallow puddles beyond it; on the left the old cobbled road, sunk in earth, ends at the plants under the cliff.
The green shapes at the rocks' feet are clumps of bracken gone rust and olive, nettles and brambles. The long orange-brown cylinder lying on the ground is a fallen grey trunk without bark, a little sunk in the earth, and the short orange-brown cylinder is an old axe-cut stump.
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs. The road's old cobbles stay where the input shows them: uneven grey stones sunk in mud.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: earth browns, mud grey-browns, olive and straw grass, stone grays, weathered wood, undyed wool; no saturated colors, no glow.
No new paving, no stone stairs, no arches, no crenellations on wooden walls, no banners, no painted lettering, no fresh or new-looking timber, no lush green, no flower beds, no snow, no fire, no lit lanterns, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

### E5 — The yard from the keep's roof

How the yard reads from the fort's tower (vista V3): who stands where, and who is late.
Input: `refs/E5 yard from the keep ref.png`. Save as `E5 yard from the keep.png`.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Photorealistic surfaces with natural soft shading: no drawn contour lines, no ink lines, no comic or cel-shaded look.
Edit the first input image: keep exactly the same framing, camera height, perspective and proportions, so that the result could be laid over the first image and every edge would match. Repaint the surfaces only; ignore the hard cast shadows of the first image. All log and shingle buildings, their roofs, the long log wall, the gate, the red banners, the stone blocks, the grey rocks and the cobbled road are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder, ball and sheet is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No flat single-coloured surface may remain in the result. Do not add, move or remove buildings, and add no object where the first image shows none. The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout. In the second image only, do not copy: the tall grass in the foreground, the barrel against the house, the bare mossy slope behind the rocks.
High steep view from the top of a stone tower, looking down and north over an open yard outside a camp's gate. The cobbled road comes from the gate at the top and bends across the middle of the yard toward the lower right. At the road's right edge, near the gate, a narrow board on two posts seen from its end; below it a round well with a small roof and a trough. Right of the well, a small steep-roofed house with a stone chimney, a tub, and two rows of stretched cloth beside it; above it, across an earth road, the long low roof of an open cart shed against the log wall. At the bottom right edge a few grey rocks and clumps of bracken lie at the foot of the cliff among its grass. Below and left of the road the yard is one wide empty field of trodden mud, with a little thin grass at the very bottom. Darker worn lines of earth join the gate, the well, the house and the buildings on the left. The camp behind the log wall stays exactly as it is. The mud is firm, with at most two puddles, each smaller than the well; no standing water anywhere else. The small yellow, white, orange and bright green shapes are placeholders too, however small: none of those flat colours may be left.
The upright mid-brown slab on two orange-brown posts is a board of weathered planks with rows of short wooden pegs. The grey ring is a workers' well: a low round wall of rough fieldstone, its rim worn smooth by ropes, with two rough posts, a log windlass with a crank and rope, a small roof of split grey shingles, a wooden bucket on the rim, and a short hollowed-log trough beside it. The large grey-brown slabs are the steep roof of a small timber house: split grey shingles, some replaced, some mossy, over weathered board walls with log corner posts. The orange-brown slabs at its left end are the shutters of a wide window. The grey block is its rough stone chimney. The off-white sheets between orange-brown posts are lengths of coarse undyed wool cloth stretched on tenter frames of peeled poles, held along the edges by small hooks, damp and slightly sagging, one of them dull rust-brown. The pale yellow cylinder is a tall rinsing tub of weathered staves with iron hoops. The orange-brown posts with a grey-brown sloping slab are a low open cart shed: heavy rough posts, a single-slope roof of split grey shingles and long boards, a back wall of upright planks and half-height boarded ends. The green balls are clumps of bracken gone rust and olive, nettles and brambles.
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs. The road's old cobbles stay where the input shows them: uneven grey stones sunk in mud.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: earth browns, mud grey-browns, olive and straw grass, stone grays, weathered wood, undyed wool; no saturated colors, no glow.
No new paving, no stone stairs, no arches, no crenellations on wooden walls, no painted lettering, no fresh or new-looking timber, no lush green, no flower beds, no snow, no fire, no lit lanterns, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

### E6 — The tailor's workshop, inside

A table, a loom and a coat for a man who will pay in a month.
Input: `refs/E6 tailor inside ref.png`. Save as `E6 tailor inside.png`.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Photorealistic surfaces with natural soft shading: no drawn contour lines, no ink lines, no comic or cel-shaded look.
Edit the first input image: keep exactly the same framing, camera height, perspective and proportions, so that the result could be laid over the first image and every edge would match. Repaint the surfaces only; ignore the hard cast shadows of the first image. The log buildings, the fort's wall and the ground seen outside through the window and the doors are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder, ball and sheet is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No flat single-coloured surface may remain in the result. Do not add, move or remove buildings, and add no object where the first image shows none. The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout. In the second image only, do not copy: the tall grass in the foreground, the barrel against the house, the bare mossy slope behind the rocks.
Interior view at eye level inside a small timber workshop, looking west toward its wide open window and its open front door. Under the window stands a long heavy cutting table with a folded length of cloth and a pair of iron shears on it; an unlit lantern hangs above it. On the left, close, an upright loom with a half-woven piece of cloth, and behind it an open back door with a tub outside. On the right, beside the front door, a wooden stand with a half-finished workman's coat pinned on it, and a ladder that climbs to a sleeping loft, whose plank floor and thick front beam cross the top of the view. Bare plank floor with threads and scraps of wool.
The mid-brown surfaces are walls, floor and loft of weathered planks; the grey strips along the floor are the top of a fieldstone sill. The orange-brown poles and beams are log posts, the loft beam, the ladder, the loom's frame and the coat stand, dark and worn smooth. The orange-brown table is a cutting table of thick planks. The off-white shapes are cloth: the piece on the loom, the folded length on the table and the coat of coarse undyed wool with its seams still open. The black shape on the table is a pair of large iron shears. The yellow box is a plain iron lantern, unlit. Outside, the pale yellow cylinder is a tub of weathered staves, the orange-brown block a hollowed-log trough, and the small orange-brown shape far behind the tub the end of a fallen grey trunk.
Cold diffuse daylight comes in through the wide window and the door; the back of the room is dim. Muted earthy palette: weathered wood, undyed wool, dull rust-brown, stone gray; no saturated colors, no glow.
No new paving, no stone stairs, no arches, no crenellations on wooden walls, no banners, no painted lettering, no fresh or new-looking timber, no lush green, no flower beds, no snow, no fire, no lit lanterns, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

### E7 — The yard at night

How little light it gets, and who still works.
Input: `refs/E7 yard at night ref.png`. Save as `E7 yard at night.png`.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Photorealistic surfaces with natural soft shading: no drawn contour lines, no ink lines, no comic or cel-shaded look.
Edit the first input image: keep exactly the same framing, camera height, perspective and proportions, so that the result could be laid over the first image and every edge would match. Repaint the surfaces only; ignore the hard cast shadows of the first image. The open gate at the left edge, the guard's shelter, the tall log wall, the two loose stones, the cobbled road, the stone blocks, the ruins on the hill and the distant log buildings are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder, ball and sheet is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No flat single-coloured surface may remain in the result. Do not add, move or remove buildings, and add no object where the first image shows none. The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout. In the second image only, do not copy: the tall grass in the foreground, the barrel against the house, the bare mossy slope behind the rocks.
View at night from the south-west corner of the yard, looking north-east across the empty middle. Right of the middle the small steep-roofed house: the warm light of one lantern inside its open window, falling on the counter and a little of the earth before it; on its right a tub and two frames of stretched cloth, grey in the moonlight. Left of the house the round well with its little roof, a dark shape, and behind it, against the tall dark log wall, the low open cart shed with one small lantern hanging from its front beam, lighting the side of a covered wagon. Further left the board on two posts. The cobbled road and the mud in the foreground are dark, with shallow puddles that dully show the sky.
The mid-brown walls with orange-brown posts are a small one-and-a-half-storey timber house: weathered boards of different widths, patched with odd pieces but tight and cared for, log corner posts, on a low sill of fieldstone, with a rough stone chimney. The grey-brown slabs are its steep roof of split grey shingles, some replaced, some mossy. The orange-brown slabs at the wide window are its shutters: the lower one folds down into a counter, the upper one is propped open as an awning. The black shape on the bracket is a trade sign: a pair of large iron tailor's shears hanging from an iron arm. The off-white sheets between orange-brown posts are lengths of coarse undyed wool cloth stretched on tenter frames of peeled poles, held along the edges by small hooks, damp and slightly sagging, one of them dull rust-brown. The pale yellow cylinder is a tall rinsing tub of weathered staves with iron hoops. The grey ring is a workers' well: a low round wall of rough fieldstone, its rim worn smooth by ropes, with two rough posts, a log windlass with a crank and rope, a small roof of split grey shingles, a wooden bucket on the rim, and a short hollowed-log trough beside it. The orange-brown posts with a grey-brown sloping slab are a low open cart shed: heavy rough posts, a single-slope roof of split grey shingles and long boards, a back wall of upright planks and half-height boarded ends. The mid-brown box on dark wheels is a heavy four-wheeled freight wagon that has not moved for weeks: plank sides, iron-rimmed spoked wheels sunk a little in the earth and chocked with stones, its draw pole resting on a block. The off-white shape on it is its load under a sheet of dirty sackcloth tied down with rope, dusty, with dead leaves in the folds. The upright mid-brown slab on two orange-brown posts is a board of weathered planks with rows of short wooden pegs.
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs. The road's old cobbles stay where the input shows them: uneven grey stones sunk in mud.
Night, clear and cold, dim blue moonlight, deep shadows. Two small warm lights only: the lantern inside the house's open window and the lantern under the shed's front beam. Their orange light dies a few metres away. Muted palette: night blues, dark wood browns, mud grey-browns; no other light, no glow around objects.
No new paving, no stone stairs, no arches, no crenellations on wooden walls, no painted lettering, no fresh or new-looking timber, no lush green, no flower beds, no snow, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

---

## Build brief (facts the build keeps)

Measured in the scene on 2026-12-29 and on the shapes used for the captures (world x east, z north).

| Thing | Where | Size |
|-------|-------|------|
| Ground | y 0 over the muster ground, a step up to 0.4 between x 8 and 12, 0.4–0.5 on both eastern plots, 0 south of z −14 from x 14 on | Seat every post on the ground |
| Muster ground | x −4.5..11, z −20.5..1, open to the rocks at the fort's foot | Middle empty: a cart turns in it. The cobbled Company road crosses it from the gate to the fort foot path and stays |
| Muster board | first (4.6, 2.6), facing the gate way; since 2026-12-29 (−7.4, 1.8), against the store's north wall, facing north | 2.4 m wide, posts to y 2.4, under the store's eave; no cap, no marks |
| Well | (7.2, −3.2) | ring 1.7 m across, 0.85 m high; roof top y 2.9; trough on its south side |
| Tailor's house | x 11.5..17.8, z −10.5..−5, gable to the west | floor y 0.55, eaves 3.1, ridge 5.5; loft floor y 2.8 from x 14.6 east |
| Its openings | door z −6.7..−5.7 and window z −9.9..−7.3 in the west gable; back door in the south wall, x 12.6..13.6 | doorways 1.0 × 2.1 m; window sill y 1.4, top 2.6 |
| Cloth frames | two rows facing the yard: x 14.2 (z −14.1..−11.4) and x 16.3 (z −14.9..−11.4); tub at (11.95, −11.05) | 2 m high |
| Convoy shed | x 11..19.6, z 4.2..8.6, its back against the palisade, open to the south (captures and artworks: 2.1 m further south) | roof y 3.5 at the front, 2.6 at the back |
| Wagon | centre (15.9, 6.0), along the road | 3.6 × 1.7 m, load top y 2.35 |
| Bunk; crates; barrels | (12.35, 7.8); (18.65, 5.15); (18.8, 7.2) | bunk 1.9 × 0.85 m; three crates of 0.7 m |
| Rock face behind them | the bare slope at the keep's foot (x −3..6, z −27..−24.3) and the green face beside the side entrance (x 8..11, z −23.5..−21.5) | 13 kit slabs (`SM_Rock_08/09`), laid like `FortWestCliff`: against the slope, sunk, 0.7–1.15 m proud; tops at most y 3.6 west of x 6 and y 4.4 east of it; about 14,000 triangles |
| Rocks and plants | a band against the keep's north wall (x −3.5..3.3, z −27..−23.7) and the cliff's foot (x 3..11, z −23..−20.5); trunk (−3.3, −24.7) to (−1, −23.9); stump (2, −23.7) | rock tops at most 1.1 m over the ground they stand on |

Constraints:

- **Lanes:** gate way x −2..2; quarry road z −2.7..1.3; 3 m past the tailor's south corner, along (10, −11) to (16.5, −19.3); 5 m from the yard to the
  tavern lane, north of the band (no trunk or rock past z −23.7 there, none west of x −3.5); fort road 5 m; tavern lane and store front 3 m.
- **Neighbours stay:** Zoller at (5.5, 6.5) and the guard's corner; the Stoneworks' `Stack_0` (from x 18.9) and `Quarry4`'s work spot (20.6, −4.3);
  `PalisadeFoot/Digging/Company_Stub` at (15.6, 8.15) behind the shed; the three healing plants at (8.9, −17.6), (9.5, −16.1), (11.2, −16.5).
- **Two night waypoints lie in the plots:** `CompanyGuard_CompanyYard`'s `WP_3_Stoneworks` (15, 5) and `WP_4_YardEast` (18, −12). They move to (15, −0.7) and
  (10.2, −12.4), both on today's NavMesh (user, 2026-12-29).
- **Height:** nothing over about 5.5 m, so the fort tower keeps its foot in the view from the camp square (S6) and the yard adds no landmark.
- **No way over the palisade:** its top is about 5.5 m, a jump rises 1.27 m. The shed's roof ends 2.6 m high on that side; check it with the search of
  `Editor/World/CLAUDE.md` → Play tests, props at the palisade's foot included. The low band keeps its tops
  under y 1.8. The rock face behind it must not become stairs: the ledges above start at y 5, so no top over y 3.6 west of x 6, checked with the same search.
- **The rock face is clad like the fort's other cliffs** (user, 2026-12-29): pieces of the yard's own root (`Rocks_KeepFoot`, `Rocks_CliffFoot`), because
  `FortWestCliff` has no triangles left in its budget. Kit rocks, their materials untouched, Not Walkable, own colliders. First poses: the E4 capture. Fill the
  hollow under the big slab at (1.7, −26.3), where the green slope still shows in E4.
- **Anchors for later NPCs:** the tailor's bed, work spot and counter, the carter's bunk and seat. No NPC, shop, lock or restricted area in this build.
- **Two rounds:** the muster ground and the tailor, then the shed and the rocks.
- **Budget:** 60,000 triangles for all of it.

**Ground brief** (data in `camp-ground.json`, laid after the build):

- No zone covers the yard: new packed zones over the muster ground and the two plots (with `keepCobble` where the road is cobbled), a grass strip along the band, thin
  toward the yard (the ground there already carries grass paint).
- Worn lines: gate to the board and on to the quarry road; gate to the fort road; gate to the well; quarry road to the tailor's counter; the counter to the fort foot
  path; store front to the well. `forge-porch` and `square-guard` stay.
- Wet: round the well and its trough, under the tailor's south eaves, the low hollow in the middle of the yard, round (4, −14). Stony: the rocks' feet, the shed's front.
- Grass at the feet of the house, the board and the well, under the cloth frames, behind the shed; none in the middle.
- Clutter: straw at the wagon and the bunk, stones at the rocks. Pebbles (571 of 575), stones (401 of 410) and charcoal (49 of 49) are nearly or fully used.
- Decals: ruts on the quarry road and boot prints on the muster ground need a higher cap (325 of 325 used): raised to 345 (user, 2026-12-29).

---

## As built (2026-12-29)

19 movable pieces, 31,710 triangles of model, 59,406 with the kit rocks (budget 60,000); the tailor's goods add 8,700. Captures in Play, by day and at 23:00:
`Artworks/Starting area/Camp/Company yard/built/`. Pipeline, contract, moving a piece, known limits: `Prefabs/World/CompanyYard/CLAUDE.md`.

**Changed by the user after the build:**

- **The board** stood at (4.6, 2.6), in the way. It now leans on the Company store's north wall at (-7.4, 1.8), west of the porch, facing north, without its cap
  and its painted marks ("they are useless"); the pegs stay. E1 shows the old place.
- **The shed** left a gap behind it: it stands 2.1 m further north with its wagon, bunk, crates and casks, its back against the palisade. `Company_Stub` left
  `palisade-foot.json`: the shed stands there.

**Differs from the artworks and the brief:**

- The tailor's hearth is cold: nobody lives there yet. His walls are 2.53 m high, to keep the roof out of the back doorway.
- The tub stands west of the back door, the stool against the cutting table: it blocked the way to the ladder.
- The cloth wears `M_Int_WoolRust`, `M_Int_WoolGrey` and a new `M_Camp_WoolPale`: the camp's rust, worn and grey cloth came out near black in Play.
- **Roof moss** is ragged cut-out patches (`M_Camp_RoofMoss`) over plain shingles. The first build's moss-green shingles did not read as moss.
- To stay in budget one slab was dropped at the keep's foot and two boulders became small stones; one slab was added over a bare strip at (9.4, -22.3).
  13 slabs in all, none of `SM_Rock_07`.
- The well's ring and roof stand 0.4 m into the quarry road's 4 m: 3.6 m are free there.
- The length broken off the trunk lies up to z -23.0, past the brief's -23.7. The 3 m tavern lane and the worn line north of it stay clear.
- The keep shades its own foot at 9, 12 and 16 h: the rocks read much darker than in E4.
- **The rocks can be climbed** onto the fort's cliff, against the brief. So can the older rocks and the bare slope beside them: see the prefab's *Known limits*.

**Ground:** three zones without clutter (`company-yard`, `yard-shed`, `yard-fort-foot`), nine new lines (listed in the prefab's `CLAUDE.md`), eight spots, and cart ruts and boot prints on
four routes: 24 decals more (349 of 365, the cap raised twice on the user's word). The cobbled road keeps its paint (`keepCobble`). Clutter
elsewhere: two scraps at `gang-firewood` dropped (1,195 pieces now), under a hut's awning, not this site's doing. The brief's straw at the wagon is part of the shed's model.

---

## Verdict log

"Kept?" is the user's call.

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|---------------------------------------|
| E1 | 2026-12-29 | **Kept** (user) | First try. "Background rocky surface against the fort cliff should be like its already done on other surfaces of the fort cliff": see the rock face in the brief. **Carry:** the board with chalk marks and pegs, the well (rounded fieldstone, windlass with rope and crank, log trough), narrow upright boards and shingles on the house, the band of rocks, rust bracken and low plants, bleached trunk and stump, dark mud with shallow puddles. **Ignore:** the tall grass in the right foreground (walked ground), the barrel against the house's north wall, the bare mossy slope behind the rocks. **Differs from the capture:** the marks sit on dark squares; the shears hang from the gable's top; the roofs carry a lot of moss |
| E2 | 2026-12-29 | **Kept** (user) | First try. **Carry:** boards of uneven widths with a few patches, thin fieldstone sill, flat doorstep, counter that folds down on two struts under a propped board awning, loft hatch with small shutters, staved tub, one rust-brown cloth among the undyed ones, iron shears on an arm between door and window. **Ignore:** the tall grass tufts at the path. **Differs:** three cloths show instead of four |
| E3 | 2026-12-29 | **Kept** (user) | First try. **Carry:** round posts with their beam ends showing, a single slope of split shingles, plank back wall, wagon wheels chocked with stones, the drawbar resting on a log, a stained and roped cover with dead leaves in its folds, straw, crates with rope handles, sacks and a blanket on the bunk, wheel ruts running out of the shed. **Ignore:** the tall grass in the foreground |
| E4 | 2026-12-29 | **Kept** (user) | First try, from the capture retaken with the rock face. **Carry:** slabs of the same rock as the cliff, grey fallen stones in front, rust bracken against dark green nettles, thin straw grass ending in mud. **Ignore:** the green slope left under the big slab, the size of the large puddle in the middle. **Differs:** the trunk leans on the rocks, with a broken piece beside it; the capture has it lying flat; the stump is wider |
| E5 | 2026-12-29 | **Kept** (user) | Second try (the first turned the yard into ponds). A layout view: the middle is empty, the lanes read, the house and the shed stay lower than the palisade line. **Carry:** firm dark mud, few puddles, grass only at the edges. **Ignore:** the tub, cloth frames, shed posts and lantern left in placeholder colours (E2 and E3 show them), the very green roof |
| E6 | 2026-12-29 | **Kept** (user) | First try. **Carry:** the loom with its warp and half-woven cloth, heavy cutting table under the window, unlit lantern above it, scraps and threads on the planks, loft on a round beam with a plain ladder. **Ignore:** the turned, curved foot of the coat stand (too modern: a post on crossed blocks), the scales sign seen outside |
| E7 | 2026-12-29 | **Kept** (user) | First try. **Carry:** two warm lights that die within a few metres, the dark middle. **Ignore:** the third lantern in the guard's corner beside the board (not part of this build), the light reaching the puddles in the foreground |

Tripo Studio, Nano Banana Pro, 2026-12-29: 8 images (one retry, E5), 160 credits.

### Answers (decided by the user on 2026-12-29)

The user kept E2 to E7 and the answers below as proposed.

1. **Walls and roof:** E2. Patched but tight; moss on the lower third of the roofs only.
2. **Window:** the fold-down counter under a propped awning (E2).
3. **Cloth:** four pieces, one of them dull rust-brown.
4. **Board:** chalk marks on dark squares, one row of pegs under each (E1). **Changed by the user after the build (2026-12-29):** no marks, and the board against the store's wall, out of the way.
5. **Well:** with its small roof.
6. **Shed's roof:** shingles only.
7. **Wagon:** a few weeks: dead leaves on the cover, chocked wheels, no plants growing through it.
8. **Rocks:** bracken and nettles in the gaps; the trunk leaning on the rocks as in E4 if it gives no way up, else lying flat; the stump stays.
9. **Ground:** dark firm mud, two or three small puddles, grass only at the edges.
10. **Night:** two lanterns, none at the well.

The trade sign goes on its arm between door and window (E2), at eye level from the road, not at the gable's top (E1).

### Build (agreed by the user on 2026-12-29)

A generated prefab in movable pieces with its own place command, like `CampSquare` (`Prefabs/World/CampSquare/CLAUDE.md`), under the hand-owned root
`Area1_Blockout/CompanyYard`.

| Round | Pieces |
|-------|--------|
| 1 | `MusterBoard`, `Well`, `WellTrough`, `TailorHouse` (with its interior, sign and lantern), `Tub`, `ClothFrames_West`, `ClothFrames_East` |
| 2 | `ConvoyShed` (with its lantern), `Wagon`, `Bunk`, `Crates`, `Barrels`, `Rocks_KeepFoot`, `Rocks_CliffFoot`, `Rocks_Band` in three parts, `Trunk`, `Stump` |
