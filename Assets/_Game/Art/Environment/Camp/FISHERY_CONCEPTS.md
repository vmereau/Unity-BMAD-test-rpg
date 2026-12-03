# Fishery Concepts — reference captures, prompts and build brief

> Read when generating or judging a docks fishery artwork (F1–F7), or before building the fishery and the pier.
> Art rules these prompts follow: `Art/ART_DIRECTION.md`; camp rules: `CLAUDE.md` (this folder); the guard post, its
> neighbour and the model for a build in pieces: `GUARD_POST_CONCEPTS.md`; the quay the pier joins: `QUAY_CONCEPTS.md`;
> the ground: `GROUND_CONCEPTS.md`. Spec: `spec-area-1-docks-fishery`.

The fishery is the beach of the Company compound between the compound gate and the pier
(`Area1_Blockout/StagingYard` and `Docks`, x −40..7, z 59..77). Before this pack it was a graybox: a box cart shed
with two carts, a box smokehouse, loose crates, sacks, two net racks and a gutting table, and a pier of kit pieces
that stood 0.76 m above the warehouse quay and 3–5 m away from it. This pack fixes its look before the build: seven
captures with temporary massing shapes, one image-to-image prompt per capture, and the facts the build must keep.

---

## The place

- **Who built it.** The Company owns the river and its fish; the workers fish at night on the far side of the lake
  because they may not fish here. The Company's own fishermen land the catch on this beach, gut it at the
  waterline, salt it or smoke it, and pack it in casks that leave by cart for the canteen and the warehouse.
- **Build quality.** A workplace nobody lives in: poorer than the guard post across the road (plank sheds on posts,
  board roofs), better than a worker's hut. Wet, greasy, soot-stained, mended with whatever was at hand.
- **The smokehouse.** A tall narrow plank shed, 3 × 3.5 m, its door toward the road. Inside, poles of split fish
  hang over a smouldering fire pit. The one room the player can enter.
- **The salting lean-to.** Open-fronted, behind the smokehouse against the compound fence: a salt bin, a brine
  trough, casks being packed, new barrels from the cooper stacked outside.
- **The cart shed.** Open to the road, three posts in front: one cart inside, one outside with a wheel off.
- **The drying racks.** Three pole racks of split fish in the middle of the beach: what tells the place from the road.
- **The gutting station.** A heavy table at the waterline, offal barrels, a wash trough, planks over the mud.
- **The net yard and the boat slip.** Nets hung to dry on two racks, a mending bench, wicker fish traps; one skiff
  hauled up on log rollers, one turned keel-up on trestles being tarred.
- **The pier.** Rebuilt in the quay's wood, its deck level with the quay: a landing stage that continues the quay
  west, a finger pier out to a T-head, a stair down to a low float where the skiffs unload.
- **At night** the smokehouse embers glow through its door and one lantern hangs at the cart shed; the beach is dark.
- Nothing here is gameplay yet: no NPCs, no loot, no lock. The beach and the pier stay inside `RA_Docks` (21–06).

## What the artworks should settle

Judge these on the results and write the answers in the verdict log: they decide what is modelled.

1. **The smokehouse**: plank walls under a board roof, or a taller shingled one like the guard post; how the smoke
   gets out (gaps under the ridge, a louvre, soot only).
2. **The drying racks**: plain posts with two rails as captured, or A-frames with poles.
3. **The pier's edge**: a bare deck with mooring posts as captured, or a rail on one side.
4. **How the landing stage meets the beach**: a ramp of planks as captured, or a step.
5. **The skiffs**: clinker-built and tarred black, or bare grey wood.
6. **How much dressing** before the beach stops reading as open.
7. **Night**: the smokehouse glow and one lantern, or a third light on the pier.
8. **The waterline**: shingle and stones, or mud to the water's edge.
9. **Ground**: whether the beach shows separate worn walks (road → sheds, racks → table → pier) or is trodden all
   over; how far grass comes down from the road and the fence.

---

## How to generate

1. Give the tool the capture as the **input image** (`Artworks/Starting area/Camp/Docks/Fishery/Refs/<name> ref.png`,
   1920 × 1080). Image-to-image, keeping the composition.
2. Build the prompt: copy the **template** below and paste the view's paragraph in place of the `{VIEW}` line.
3. Save the result beside the `Refs` folder under the name given (`Artworks/Starting area/Camp/Docks/Fishery/`).
4. Generate **F1 first** and judge it before the others: it sets the look the rest must match. Then add the accepted
   F1 (or `Guard Post/G1 from the delivery road`) as a second reference image to every later view and append this
   sentence to the template's second line:
   `The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout.`
5. **F5 is an interior** and **F7 is the night view**: each replaces the template's fifth line, as given under the
   view.
6. Fill the verdict log at the end.

In every capture the log palisades, the earth banks and rocks, the trees, the river, the warehouse with its ramp,
its quay and the barge, the guard post, the peeled logs on trestles by the landing stage (the palisade's repair
yard) and the moored punt at the pier head are real. The tall flat dark-brown posts, lintel and slabs at the west
end of the road are the compound gate's graybox: this pack does not redesign it. Every smooth single-coloured shape
is a temporary massing placeholder, by colour:

| Placeholder | Stands for |
|-------------|-----------|
| Flat mid-brown walls | Plank walls: the smokehouse, the salting lean-to, the cart shed |
| Flat grey-brown slabs | Roofs: smokehouse, lean-to, cart shed |
| Grey disc | The smokehouse's fire pit: a ring of stones round embers and ash |
| Light orange-brown slabs, boxes and poles | Carpentry: the pier's decks, stair and float, the plank ramp, shed posts, the door leaf, drying racks, fish poles, net rack frames, tables, the trough, the salt bin, the bench, trestles, planks on the mud, oars, the carts and their wheels |
| Darker orange-brown upright cylinders | The pier's piles and mooring posts |
| Light orange-brown lying cylinders | Log rollers under the skiff |
| Pale yellow cylinders | Barrels and casks |
| Off-white flattened balls | Sacks of salt |
| Dark brown boxes and short cylinders | Crates; wicker fish traps (the short cylinders); the long box by the smokehouse is a stack of split firewood, the cylinder near it a chopping block |
| Small dark-red slabs | Split fish hung to dry or smoke; fish on the gutting table |
| Grey-green sheets | Fishing nets hung to dry |
| Slate-blue long rounded shapes | Wooden skiffs (one on rollers, one keel-up on trestles, one moored at the float) |
| Small yellow box | Lantern on the cart shed's post |
| Black ball | A tar pot |

The NPCs were hidden for the captures.

---

## Template (same for all seven views)

Keep every line **verbatim**; only `{VIEW}` changes (and the fifth line for F5 and F7).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every structure exactly as they are. Keep the shapes of the terrain, the river and the trees, and repaint their surfaces; ignore the hard cast shadows of the input. The tall walls of upright sharpened logs, the earth banks and mossy rocks, the large plank warehouse with its ramp, its weathered plank quay with barrels, crates and a lantern post, the moored boats of dark wood, the fenced guard post and the peeled logs lying on trestles are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder, ball and rounded shape is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. Any other flat dark-brown post, beam or slab not described below is a heavy plain timber gate post or gate leaf of the same camp. Do not add, move or remove buildings, and add no object where the input shows none.
{VIEW}
The place is the fishery of a trading company's labour camp, on a river beach below its log palisade. The flat mid-brown walls are rough plank sheds: posts of pitch-stained dark oak set in the ground, weathered horizontal planks nailed between them with gaps, greasy and soot-darkened near the smokehouse door and under its ridge. The flat grey-brown slabs are roofs of rough overlapping boards, grey and weathered, a few boards replaced. The grey disc is a ring of fire-blackened stones round a bed of ash and embers. The light orange-brown slabs over the water and along the shore are a pier of thick weathered planks on bearers, grey and worn like the quay it joins, with a plank stair down to a low float; the darker upright cylinders are its tarred timber piles and mooring posts with rope wear. The other light orange-brown boxes and poles are plain camp carpentry in weathered wood: shed posts, a plank door on blackened iron strap hinges, drying racks of peeled poles, a heavy gutting table of split planks, a wash trough hollowed from a log, a salt bin, a bench, trestles, planks laid over the mud, oars, and two-wheeled handcarts with spoked wooden wheels. The pale yellow cylinders are oak casks and barrels with rusted iron hoops. The off-white flattened balls are full sacks of rough undyed linen crusted with salt. The dark brown boxes are plain plank crates; the short dark brown cylinders are wicker fish traps; the long box by the smokehouse is a stack of split firewood and the cylinder beside it a chopping block. The small dark-red slabs are split, gutted river fish hung by the tail, brown and leathery from smoke and wind. The grey-green sheets are coarse knotted fishing nets hung to dry, with cork floats. The slate-blue rounded shapes are small clinker-built wooden skiffs, tarred dark, worn and scraped. The small yellow box is an iron lantern on a bracket; the black ball is a soot-black iron tar pot.
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Litter lying flat on the ground: pale wood chips and curls of bark near cut wood, scattered straw, grey ash and charcoal round a fire, small stones, a few twigs. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs. Toward the water the beach turns to wet grey-brown mud and river stones, with fish scales, a few fish bones and rope ends near the gutting table.
Overcast sky, cold diffuse daylight, damp air, wet mud. Muted earthy palette: weathered wood browns and greys, stone grays, mossy greens, earth browns; no saturated colors, no glow.
No masonry walls, no cut stone blocks, no brick, no plaster, no half-timbered infill, no glass windows, no upper storey, no towers, no signboard, no painted sign, no sails, no masts, no large ships, no fresh or new-looking timber, no cobblestones, no paving, no laid gravel paths, no lush green, no snow, no fire, no lit lanterns, no smoke, no fog, no light rays, no animals, no birds, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

---

## Views

### F1 — From the delivery road (the look-setting view)

Input: `Refs/F1 from the delivery road ref.png`. Save as `F1 from the delivery road.png`.

```
View at eye level from the edge of the delivery road, looking north down a short grassy slope to the river. On the left stands the smokehouse, gable end to the viewer: a tall narrow plank shed under a steep board roof, its plank door standing open, a few smoked fish on poles seen in the dark inside, soot above the doorway. Against its right wall, a stack of split firewood and a chopping block. On the right stands the cart shed, open toward the viewer under a low single-slope board roof on three posts: a two-wheeled handcart inside with its shafts on the ground, a few crates in the back corner, an iron lantern on the left post. Between the two buildings, lower down, a group of barrels, and behind them the river and the wooded far bank, which stay as they are. At the right edge, the end of a drying rack with split fish. The ground is grass and worn earth: a trodden path runs from the road to the smokehouse door and another into the cart shed, with wood chips round the chopping block. At the far left edge, the log palisade.
```

### F2 — The beach from the pier head

Input: `Refs/F2 beach from the pier head ref.png`. Save as `F2 beach from the pier head.png`.

```
View at eye level from the head of the pier, looking south-west along the beach. In the foreground the pier's plank deck with a crate and three mooring posts; at the right edge, the dark prow of a moored boat, which stays. Across the water, the beach rises gently from the river: wet mud and river stones at the waterline, trodden earth higher up. On the beach, in the middle, two small skiffs: one lying on log rollers with its bow toward the water, one turned keel-up on two trestles with a tar pot and oars beside it. Behind them a fishing net hangs to dry on a pole rack, with wicker fish traps at its foot. Further back, three racks of split fish, a heavy gutting table with barrels near the water, and behind those the cart shed, the tall smokehouse and the low lean-to against the fence. On the left, the peeled logs on trestles and the plank landing stage, and above them the rock bank and the tall log palisade. In the distance the dark gate posts and a faded red banner on its pole stay as they are. The log fence on the right runs down into the river.
```

### F3 — Quay and landing stage

Input: `Refs/F3 quay and landing stage ref.png`. Save as `F3 quay and landing stage.png`.

```
View at eye level standing on the warehouse quay, looking west. The foreground is the finished quay: its worn plank deck, a net on an A-frame, a coil of rope, a mooring post, a barrel, two crates and the lantern post at the right; all of it stays exactly as it is. Straight ahead the quay continues without a step into the new landing stage, a deck of the same weathered planks at the same height, with a barrel and a crate at its river edge. From it a narrow plank pier on tarred piles runs out to the right over the water to a wider pier head with mooring posts, wicker fish traps and a crate; a dark punt is moored under it and stays. Beyond the landing stage, the peeled logs on trestles, then the beach with two skiffs, a net rack and, far off, the fishery's sheds against the log fence. On the left, the foot of the warehouse ramp on its posts, the earth bank and the rutted delivery road running to the dark gate in the distance. The ground beside the deck is churned mud with cart ruts and small stones.
```

### F4 — Gutting station and racks

Input: `Refs/F4 gutting station and racks ref.png`. Save as `F4 gutting station and racks.png`.

```
View at eye level from the waterline, looking south-west up the beach. In the right foreground stands the gutting table: a heavy top of split planks on two plank trestles, stained dark, with a few gutted fish and a knife on it; behind it two barrels for offal. In the lower right corner, the end of a log wash trough. Three wide planks lie on the mud from the table toward the racks. On the left, two long drying racks of peeled poles on plain posts with crossed feet, each with two rows of split fish hanging by the tail. Behind the racks, a two-wheeled handcart tipped on its side with one wheel off. In the middle distance the back and side of the cart shed under its board roof, and right of it the low salting lean-to with casks and barrels stacked in front, against the fence of upright logs that closes the background on the right. Behind everything on the left, the tall log palisade and a faded red banner. The ground is wet grey-brown mud with river stones, fish scales and puddles near the table, turning to trodden earth higher up.
```

### F5 — Smokehouse interior

Input: `Refs/F5 smokehouse interior ref.png`. Save as `F5 smokehouse interior.png`.

Replace the template's **fifth line** (`Overcast sky…`) with:

```
Interior, dim and smoky brown: cold grey daylight falls in from the doorway behind the viewer and through thin gaps between the wall planks and under the ridge, the upper corners stay in shadow. The fire pit holds grey ash and a few dull red embers, no flames. Muted earthy palette: soot blacks, dark wood browns, smoked fish browns, stone grays; no saturated colors, no glow.
```

and delete `no fire, ` from the last line. View paragraph:

```
Interior of the smokehouse, one narrow tall room seen from its doorway. Plank walls on posts, blackened with soot and shiny with old grease, darker toward the top; an open steep roof of pole rafters and the black underside of the boards, with thin lines of daylight under the ridge. Along the left and the right wall run two peeled poles, one above the other, each hung close with split river fish by the tail, brown and leathery; a fifth pole runs high under the ridge with more fish. On the floor in the middle, a ring of fire-blackened stones round a bed of grey ash and embers, with a few half-burnt alder logs. The floor is bare trodden earth, black with ash and charcoal round the pit, with a few fallen fish scales; no grass.
```

### F6 — Overview

Input: `Refs/F6 overview ref.png`. Save as `F6 overview.png`.

```
High view from over the river, looking south at the camp's north bank. In the lower left, the pier: a plank landing stage that continues the warehouse quay, a narrow pier running out over the water, a wide pier head with mooring posts and fish traps, a plank stair down to a low float with a skiff moored beside it; the dark punt under the pier head and the long barge at the quay stay. On the beach, from left to right: the peeled logs on trestles, two net racks with nets and a heap of fish traps, two skiffs (one on rollers, one keel-up on trestles), three racks of split fish with a tipped handcart behind them, the gutting table with its barrels and trough near the water, the cart shed seen from behind under its board roof, the tall smokehouse under its steep board roof, and the salting lean-to with barrels in front of it against the log fence, which runs down into the river on the right. The beach is trodden earth with worn walks from the road to the sheds and from the racks to the table and the pier, wet mud and river stones along the water, and rough grass along the fence and below the road. Behind the beach the rutted delivery road, the rock bank, the tall log palisade, the warehouse on the left and the fenced guard post on the right stay exactly as they are, and so do the huts and red banners of the camp beyond the palisade.
```

### F7 — Night, from the road

Input: `Refs/F7 night from the road ref.png`. Save as `F7 night from the road.png`.

Replace the template's **fifth line** (`Overcast sky…`) with:

```
Night, clear and cold, dim blue moonlight, deep shadows. Two small warm lights only: a dull orange glow of embers inside the smokehouse, showing in its open doorway and as thin lines between its wall planks, and the iron lantern on the cart shed's post. Their light falls a few metres on the walls, the posts and the trodden ground, and no further. A thin thread of pale smoke leaks from under the smokehouse ridge. Muted palette: night blues, dark wood browns, stone grays; no other light, no torches, no glow around objects.
```

and delete `no fire, no lit lanterns, no smoke, ` from the last line. View paragraph:

```
View at night from the delivery road, looking north-west. In the middle distance stands the smokehouse as a dark tall shape under its steep board roof, its door open, with a stack of firewood and a chopping block at its right corner. In the right foreground, the corner of the cart shed: two posts under the edge of its board roof, the lit iron lantern on the nearer left post, and a two-wheeled handcart with its shafts on the ground. Behind the smokehouse, the black wall of upright logs and the dark gate post on the left stay as they are. On the left, the pale rutted road climbs toward the gate. The ground is dark grass and trodden earth, wet where the lantern light touches it. Bare trees and a wooded hill against the night sky.
```

---

## Build brief (facts the build keeps)

Measured on the site on 2026-12-03 and on the massing used for the captures (world coordinates, x east, z north;
heights are y). The water stands at y −2.

| What | Value |
|------|-------|
| The beach | Dry land x −40..−4, from the road's edge (z 60) to the waterline: z ≈ 79 at x −42, 74 at x −22, 70 at x −10, 67 at x 2. Ground y 0.9 at the smokehouse, 0.7 at the cart shed, 0.5 at the racks, 0 at the gutting table, −0.2..0 on the shelf by the quay. No cut is needed |
| Smokehouse | 3 × 3.5 m, x −38..−35, z 63.25..66.75; ridge north–south, about y 5.2 (walls 2.8 m, pitch 45°); door in the south gable, x −37..−36, 2.1 × 1 m, leaf standing open; fire pit at (−36.5, 65.7); fish poles along both side walls at 2.0 and 2.45 m and one under the ridge |
| Firewood, block | Stack 2.4 m long against the smokehouse's east wall; chopping block at (−34.2, 62.8) |
| Salting lean-to | x −38.2..−35.7, z 67.3..71.3, back to the compound fence, open to the east, roof 2.0 → 2.6 m; salt bin, brine trough, three casks, two sacks; four barrels outside at (−34.5, 70.5) |
| Cart shed | x −32..−26, z 63..68, open to the south, roof 3.3 m at the front, 2.4 m at the back, three front posts; lantern on the west post at 2.0 m; a cart inside at (−30.5, 65.6); crates in the north-east corner |
| Cart outside | At (−24.6, 61.6), tipped, a wheel lying at (−23.3, 62.9) |
| Drying racks | Three of 4 m, along x, centred (−22, 62.8), (−20.6, 64.6), (−22, 66.4); rails at 1.3 and 1.9 m |
| Gutting station | Table 2.2 × 0.8 m at (−21, 70); barrels at (−22.7, 69.6), (−23.1, 70.2); trough at (−21, 71.2); planks from z 67.4 to 69.1 |
| Net yard | Racks 3 m wide, 1.8 m high at (−15.5, 64.2) and (−12.6, 65.7, yaw 25°); bench at (−14.2, 66.9); fish traps at (−11.2, 64.5) |
| Boat slip | Skiff (4.2 × 1.35 m) on three rollers at (−12.3, 68.6), bow north; skiff keel-up on trestles at (−16.2, 68.6), yaw 80°; tar pot at (−16.6, 69.7) |
| Landing stage | x −2.8..6.5, z 62..65.5, top at y 0, abutting the quay's west end (x 6.5); plank ramp onto the beach at its west end (x −4.5..−2.8, z 62.5..65) |
| Finger pier | x −1.2..1.2, z 65.5..73.5, top y 0, on tarred piles (riverbed y −2..−5.5) |
| T-head | x −5..6, z 73.5..76, top y 0; mooring posts 0.9 m at its corners and along its river edge |
| Stair and float | Seven steps of 0.25 m down to the west from (−5, 74.7), 1 m wide; float x −9.05..−6.75, z 73.6..75.9, top y −1.75 (0.25 m over the water); a skiff moored at (−8, 77) |

Constraints:

- **The landing stage stops at x −2.8, not x −9 as first planned:** the broken stretch's new logs lie on trestles
  on the shore at x −10..−3, z 62..66 (`BrokenStretchBuilder`, `SHORE_AT`), a place the user chose by hand.
- **The join with the quay** is open over z 61..64.8 (the quay's net rack stands on its river edge at z 64.8..65.3):
  the two decks meet at the same height with no step. The warehouse's script and prefab are not changed.
- **Kept clear:** the delivery road (z 56..60); the walk from the warehouse river ramp's foot (4, 58) onto the
  landing stage; the quay's south 2 m (the cart lane).
- **Nothing taller than 2 m east of x −12** (the hunter's fire seen from the broken stretch toward (−24, 109)): the
  net racks are 1.8 m, the keel-up skiff 1.3 m, the pier's mooring posts 0.9 m.
- **No way over the compound fence:** the lean-to's roof (2.6 m) stays under the fence's top; keep it there.
- **Things that move with the build:** `NpcPatrolRoutes/DockGuard/WP_0_Shore` (0.9, 64.6), `WP_1_WestTip`
  (−4.0, 73.5), `WP_2_EastTip` (5.4, 73.2): same x, z, down from y 0.9 to the new deck. `RestrictedAreas/RA_Docks/RA pier`
  reshaped to the landing stage, the finger, the T-head and the float. The `Boat` keeps its place.
- **Removed by the build:** every graybox child of `Area1_Blockout/StagingYard`; in `Docks`, the two hand-built
  `SM_WoodPlatformFloorKit_01a`, `DeckFloor_0`, `DeckFloor_1`, `MooringPost`, `MooringRope`.
- Doorways at least 2.1 m high and 1 m wide, steps under 0.3 m (`STARTING_TOWN.md` → Camp centre).

### Ground brief

The plot is outside every zone of `camp-ground.json` today (plain Mud, Grass below the road in the west). Starting
points, to be corrected from the artworks:

- **Zone** `fishery-beach`, about x −41..1, z 59..77, ground `packed`.
- **Worn lines** (trodden, 1.5–2 m): road (−36.5, 60) → smokehouse door (−36.5, 63.2); road (−29, 60) → cart shed
  (−29, 63); smokehouse door → lean-to front (−35.2, 69.3); cart shed's east side → racks (−22, 64.6) → gutting
  table (−21, 69.5); gutting table → net yard (−14, 66) → plank ramp (−4.5, 63.8).
- **Wet spots:** the gutting table (−21, 70.3); the slip's foot (−12.3, 70.5); the lean-to's drip line (−35.5, 69.3).
- **Stony ground:** a strip 2–3 m wide along the waterline from x −38 to x −4; the foot of the plank ramp.
- **Grass:** along the compound fence, below the road's edge (z 60..62) west of x −26, behind the cart shed.
- **Clutter anchors:** the smokehouse's fire pit (`fire`, `underCover`), the firewood stack and chopping block
  (`wood`), the lean-to's barrels and the cart shed's crates (`goods`), by piece path.
- **Decal routes:** ruts from the delivery road into the cart shed; prints on the walk racks → table → pier; a
  puddle per wet spot; an ash ring at the fire pit only if it shows outside the door.

---

## Verdict log

"Kept?" is the user's call.

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|----------------------------------------|
| F1 from the delivery road | 2026-12-03 | Yes (user, as the look reference) | **Carry:** sheds of weathered grey upright boards on dark posts, board roofs with battens, soot above the smokehouse door, fish on poles seen through the door, firewood stack and chopping block with pale chips, barrels between the sheds, handcart with shafts down, lantern on the west post, grass tufts at post feet, puddles and straw in the cart shed. **Ignore:** the river behind painted as a grassy pond; the smokehouse door painted as a wide opening with a low hatch (the door stays 1 × 2.1 m). |
| F2 beach from the pier head | 2026-12-03 | | **Carry:** skiffs tarred dark with worn bare wood inside, one on rollers and one keel-up on trestles with the tar pot and oars; net on a pole frame with wicker traps at its foot; bare pier deck with rope-bound mooring posts; mud with scattered river stones at the waterline; the beach still reads open. **Ignore:** the orange glow in the smokehouse door by day. |
| F3 quay and landing stage | 2026-12-03 | | **Carry:** the quay runs into the landing stage with no step; planks laid from the stage onto the mud; cart ruts beside the deck. **Ignore:** two sheds invented on the far bank (the fishery's sheds are far left, against the fence); the finger pier and pier head left in the placeholder orange; the stage's planks painted lengthwise. |
| F4 gutting station and racks | 2026-12-03 | | **Carry:** racks of peeled poles, each post standing on a crossed foot, two rails of split fish; gutting table of split planks on a braced frame; log trough; planks on the mud; fish scales and a puddle under the table; grass against the shed wall. **Ignore:** the ground on the right painted as a smooth rock slab. **Differs from F1:** the cart shed's back in horizontal planks (F1's upright boards win). |
| F5 smokehouse interior | 2026-12-03 | | **Carry:** upright boards with thin lines of daylight, a rail at mid-height, poles on pegs hung close with fish, open rafters, a ring of rounded stones round ash and half-burnt logs, bare earth floor with charcoal round the pit. **Ignore:** the poles left pale and clean (they are sooty). |
| F6 overview | 2026-12-03 | | **Carry:** the pier in grey planks like the quay, stair down to the float, traps on the pier head; beach trodden all over with puddles in the middle, a strip of stones along the water, grass along the fence, below the road and behind the sheds; board roofs. **Ignore:** a second table, trough and bench invented at the water on the right. **Differs from F2:** skiffs in bare wood (F2's tarred hulls win). |
| F7 night from the road | 2026-12-03 | | **Carry:** ember glow in the smokehouse door and the one lantern are enough to find the place; lantern light on wet ground a few metres round; a thin thread of smoke under the ridge. **Ignore:** the doorway as in F1. |

Generated through Meshy (`meshy_image_to_image`, `nano-banana-pro`, 16:9, 9 credits a view, 63 in all, no
regeneration). F2–F7 used the capture first and F1 second, with "upright boards nailed to rails" in place of the
template's "horizontal planks" (F1's look), and each materials paragraph cut down to what its view shows.

### Proposed answers to the nine questions (2026-12-03, waiting for the user)

1. **Smokehouse:** upright weathered boards on dark posts under a steep board roof with battens, as the other sheds;
   smoke leaves through gaps under the ridge, with soot above the door and under the ridge. A plain plank door.
2. **Drying racks:** posts on crossed feet with two rails (F4): they stand on the ground, so each rack is a piece.
3. **Pier's edge:** bare deck, rope-bound mooring posts, no rail (F2, F6).
4. **Landing stage to beach:** the plank ramp as captured (F3).
5. **Skiffs:** tarred dark outside, worn bare wood inside (F2).
6. **Dressing:** the captured amount is enough (F2, F6); nothing added.
7. **Night:** the smokehouse glow and the cart shed lantern only (F7); the quay's own lantern post stands by the pier.
8. **Waterline:** mud with a strip of scattered river stones (F2, F6).
9. **Ground:** trodden all over rather than separate walks; worn lines only from the road to the two sheds (F1, F7);
   puddles in the middle of the beach and at the gutting table; grass along the fence, below the road, behind the
   sheds and as tufts at post feet.

### Decided by the user on 2026-12-03

"Looks good proceed": the proposed answers above are accepted as they stand; the build is one generated prefab seated
by Sites as the `StagingYard` root, in 20 movable pieces (the pier with its stage, finger, head and stair is one
piece, the float another); F3 is not regenerated.

## As built (2026-12-03)

Built as one generated prefab seated by Sites as `StagingYard`, 20 movable pieces, 27,248 triangles. Pipeline and
contract: `Prefabs/World/Fishery/CLAUDE.md`. Captures: `Artworks/Starting area/Camp/Docks/Fishery/built/` (F1–F6, F8
top-down by day; F5 and F7 at 23:00 in Play). Accepted by the user on 2026-12-03.

Differs from the brief:
- The stair to the float has 0.4 m goings, so the float sits about 1 m further west (x −9.9..−7.6).
- The guard's two head waypoints stand at z 74.6.
- The smokehouse floor is levelled on the highest ground under it; the deck planks are part of the NavMesh bake.
- The pebble cap was raised from 160 to 200 (user's decision): the waterline areas hold pebbles, the cap is full again.
- The cart ruts into the shed are their own decal route (`fishery-shed-ruts`, from the road), because a route under
  about 4 m makes a single decal and the decal rules ask for at least two.
- By hand (user): `BrokenCart` nudged, the hauled-up skiff's hull turned onto the slope, the punt moored north of the
  head's west half.

Ground totals after the pass: 457 clutter pieces (pebbles 200 / 200, stones 176 / 220), 118 decals of 200.
