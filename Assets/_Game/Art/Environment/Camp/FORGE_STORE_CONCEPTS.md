# Forge and Company Store Concepts — reference captures, prompts, build brief

> Read when generating or judging a forge / Company store artwork (J1–J7), or before building the pair. Art rules these
> prompts follow: `Art/ART_DIRECTION.md`; camp rules: `CLAUDE.md` (this folder); ground: `GROUND_CONCEPTS.md`. Spec:
> `spec-area-1-forge-company-store`. Captures: `Artworks/Starting area/Camp/Forge and store/refs/`.

Before: two graybox boxes a metre apart in the Timberworks (`Area1_Blockout/TimberYard/Forge` and `/CompanyStore`). The
forge turned its back on the wood road, the Storekeeper traded at a table outside his own building, and neither man had
a bed.

---

## The place

- **Story.** The Company built both to run one loop. Iron and tools go out over the counter onto a worker's debt, come
  back broken, and Rainer mends them. It is better built than the huts, plainer than the warehouse: the Company spends on
  what earns. The forge side is black with soot; the store side is counted and swept.
- **Shape.** One range round a working court open to the Timberworks lane: the forge wing on the west, the store on the
  north, and between them a covered cart passage to the wood road with a hay-and-bale loft above.
- **Forge.** An open workshop on posts (hearth, anvil, quench trough, bench, tongs), where anyone may walk in; behind the
  hearth wall, Rainer's own room, warmed by it: a bed, a table and the good blade the Company would not pay for.
- **Store.** A porch and shop toward the inner gate: counter, shelves, the brass scales. Behind it the Storekeeper's
  room: bed, ledger desk, stock, two chests.
- **Second way in.** A ladder in the passage climbs to the loft; another goes down from the loft into the back room.
  By day Rainer sees it from his anvil.
- **Court.** An ox-shoeing stall, a mending heap in three bays (one per gang) beside the store's tool hatch, an iron
  rack, a grindstone; the charcoal bunker is outside the forge's west wall, filled from the lane side.

## What the artworks should settle

Answer these from the results, in the verdict log.

1. **Walls**: how much rubble and how much board (captures: rubble forge walls and hearth, board store on a rubble sill).
2. **Roofs**: shingles or long boards, and whether the loft's roof differs from its neighbours'.
3. **Loft gable**: vertical boards or open slats, and what the hoist door and beam look like.
4. **Soot**: how far the black spreads from the hearth onto walls, roof and ground.
5. **Shop**: how full the shelves are, and whether it reads as a counter over debt or a cosy shop (it must be the first).
6. **Court**: whether the mending heap and the iron rack read from the lane, and how rough the ox stall is.
7. **Ground**: where the forge's black cindery earth stops and the camp's brown mud begins.
8. **Night**: whether the passage lantern and the ember glow are enough from the wood road.

---

## How to generate

1. Input image: the view's capture in `refs/` (1920 × 1080). Image-to-image, composition kept, 16:9.
2. Prompt: the **template** below with the view's paragraph in place of the `{VIEW}` line.
3. Save beside the `refs` folder under the name given (`Artworks/Starting area/Camp/Forge and store/`).
4. Generate **J1 first** and judge it: it sets the look. Then give the accepted J1 as a second reference image to every
   later view and append this sentence to the template's second line:
   `The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout.`
   The second line then opens with `Repaint the first input image.`, and J1's own mistakes are named after the sentence:
   `In the second image only, do not copy: the red paint on tools and bars, the blue box, the crate beside the tool heap, the embers.`
5. **J4 and J5 are interiors and J7 is the night view**: each replaces the template's sixth line, as given under the view.
6. Fill the verdict log.

Finished objects in the captures: the log palisade, the anvil, the brass scales (J4), the two iron-bound chests (J5), the
fort tower, the camp's huts and towers in the distance. Every smooth single-coloured shape is a placeholder:

| Placeholder | Stands for |
|-------------|-----------|
| Mid-brown walls | The store's plank walls, the loft, the forge's gables |
| Light grey walls and boxes | Rubble: the forge's walls, the hearth with its hood and chimney, the store's sill |
| Flat grey-brown slabs | Roofs |
| Bright orange boxes, poles | Carpentry: posts, beams, ladders, racks, counter, benches, stall, porch deck; the big box beside the hearth is the bellows, the disc under the anvil a stump |
| Dark red bars | Iron: bar stock, tongs, broken tools |
| Blue boxes | Water troughs |
| Purple disc | The grindstone |
| Pale yellow cylinders | Casks and small kegs |
| Off-white shapes | Sacks; bedding on the beds; an open ledger on the desk; canvas slings in the ox stall |
| Dark brown boxes | Crates |
| Black surfaces | Charcoal; the doorway to Rainer's room; the loft's hoist opening |
| Small bright yellow boxes | Lanterns and candles |

Dark flat-coloured sheds at the edges (the sawpit, the carpenters' shop, the seasoning shed) are neighbours not built yet.

---

## Template (same for all seven views)

Keep every line **verbatim**; only `{VIEW}` changes (and the sixth and last lines for J4, J5 and J7).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every structure exactly as they are. Keep the shapes of the terrain and the trees, and repaint their surfaces; ignore the hard cast shadows of the input. The walls of upright sharpened logs and the stone tower are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder and ball is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No bright orange, blue, purple, yellow or red surface may remain anywhere: every one becomes real weathered wood, iron, stone, water or cloth. Any other flat dark brown block is a plain weathered timber shed. Do not add, move or remove buildings. Add no object where the input shows none.
{VIEW}
The place is the smithy and company store of a trading company's labour camp, solid and plain. The mid-brown walls are weathered planks between squared posts of dark oak, on a low sill of grey rubble. The light grey walls are rubble masonry: rough grey stones of many sizes in uneven courses with wide joints of earth and lime, larger squared stones only at corners. The flat grey-brown slabs are roofs of split wooden shingles, grey, weathered and mended, sagging a little. The bright orange shapes are heavy carpentry: squared and round timbers, grey-brown, pegged and bound with iron straps. Near the smith's hearth, stone, wood and earth are blackened with soot. Every other placeholder is named in the view description above.
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Litter lying flat on the ground: pale wood chips and curls of bark near cut wood, scattered straw, grey ash and charcoal round a fire, small stones, a few twigs. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: weathered wood browns and greys, stone grays, soot blacks, dull greens, earth browns; no saturated colors, no glow.
No brick, no plaster, no half-timbered infill, no glass, no towers, no arches, no columns, no carved ornament, no signboard, no lettering, no banners, no flags, no heraldry, no swords on display, no fresh or new-looking timber, no cobblestones, no paving, no laid gravel paths, no stepping stones, no flowers, no lush green, no snow, no fire, no lit lanterns, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

Props are named **only in the view paragraphs that show them** (`meshy-mcp.md`: every object a prompt names gets
painted). The ground paragraph is `GROUND_CONCEPTS.md`'s, verbatim; the forge's cinders are given per view.

---

## Views

Camera poses are for the built captures (position → look-at point, field of view).

### J1 — The court from the lane (the look-setting view)

Input: `refs/J1 court from the lane ref.png`. Save as `J1 court from the lane.png`.
Camera (−12, 2.1, −12.35) → (−15, 1.9, −3.5), 70°.

```
Eye-level view across a working yard shared by a smithy and a store. On the left the smithy: a shingled roof on heavy posts, open to the yard, with a dark hearth, a long stone water trough and a rack of tongs on the rubble wall inside, a rubble chimney behind the ridge; in front of it a round grindstone in a timber frame with a crank, over a small water box. In the middle a covered cart passage under a narrow boarded loft: a steep gable with a dark open hoist door, a stout beam above it with a rope and an iron hook, and a ladder standing in the passage. On the right the long plank wall of the store on its rubble sill: an open rack holding long iron bars, then three low plank bays heaped with broken tools, rusty shovels, pick heads and split handles, then a small hatch with a worn counter board and its shutter propped up. One plank crate stands by the rack. On the far right the near corner of an ox-shoeing stall: four thick posts, heavy rails and a roller beam with canvas slings. Ground: black cindery earth with clinker round the smithy, fading into brown trampled earth; two cart ruts run from the passage toward the viewer; churned mud and hoof prints at the stall; grass only in a thin line along the store's sill.
```

### J2 — The shop from the inner gate

Input: `refs/J2 shop from the gate ref.png`. Save as `J2 shop from the gate.png`.
Camera (0.8, 1.8, 4.6) → (−10, 2, −2), 58°.

```
Eye-level view of the gable end of a company store, as workers see it from the camp gate. A steep plank gable under a shingled roof, and across its foot a deep porch: a worn plank deck one low step above the mud, four squared posts, a lean-to roof of overlapping boards. Under it a plain dark doorway to the shop, an unlit iron lantern hanging from a post, a plank bench against the wall on the right, and on the left a cask, a plank crate and a full sack. To the left, behind the porch, the posts of an ox-shoeing stall and a low wooden water trough. To the right the store's long blank plank wall on its rubble sill runs back along a cart road to a covered passage with a loft gable; the tall log wall stands on the far right. Ground: the road is packed earth with shallow cart ruts; a wide worn patch at the porch step; grass and nettles only at the foot of the store's wall and along the log wall.
```

### J3 — The workshop

Input: `refs/J3 workshop ref.png`. Save as `J3 workshop.png`.
Camera (−21.6, 1.95, −9.7) → (−24.5, 1.5, −3), 68°.

```
View into an open smithy from the yard, between its posts. At the back a big raised hearth of soot-black rubble, a bed of dead charcoal on it, a stone hood above and a heavy chimney breast rising through the open rafters. Left of the hearth a large leather and wood bellows on a frame; along the left rubble wall a long stone quench trough of dark water, and above it a plank rack hung with tongs and hammers. In the left foreground a scarred plank workbench. In the middle the iron anvil on a thick oak stump banded with iron, which keeps its place and shape. Right of the hearth a closed plank door in a boarded wall leads to the smith's own room; a water cask stands beside it. An unlit iron lantern hangs on the post at the right; beyond it the covered passage. The floor is hard black earth and cinders, not planks, with iron scale trodden in round the anvil; soot has blackened the rafters, the hood and the wall above the hearth.
```

### J4 — The shop interior

Input: `refs/J4 shop interior ref.png`. Save as `J4 shop interior.png`.
Camera (−6.4, 1.95, −0.95) → (−11, 1.25, −1.7), 75°.

Replace the template's **sixth line** (`Overcast sky…`) with:
`Interior, dim: cold grey daylight falls in from the doorway behind the viewer and through the small hatch on the left, the corners stay in shadow. Muted earthy palette: dark wood browns, sackcloth greys, stone grays; no saturated colors, no glow.`

```
Interior of a labour camp's company store, seen from its door. A heavy plank counter runs across the room and keeps customers out: a thick worn top, a boarded front scuffed by boots, the small brass scales standing on it, which stay as they are, and an unlit candle in an iron holder. Behind the counter a tall rack of rough plank shelves, stocked but not full: folded cloth and small sacks on top, small kegs and clay jars in the middle, plank boxes of nails and iron fittings at the bottom, gaps where stock has run out. On the left wall a rail with shovels, a pick and spare handles hung from pegs; below it a cask and two full sacks; beside it a small hatch open to the yard. On the right a plank wall with a short shelf of plain boxes. At the back right a plain doorway into a private room with the corner of a desk. Plank walls on squared posts, a low rubble sill, open rafters and the underside of shingles, a floor of wide worn planks with mud tracked in as far as the counter and no further.
```

### J5 — The back room

Input: `refs/J5 back room ref.png`. Save as `J5 back room.png`.
Camera (−12.25, 2, 0.65) → (−15.5, 1.2, −1.7), 78°.

Replace the template's **sixth line** (`Overcast sky…`) with:
`Interior, very dim: a little cold grey daylight comes from the doorway behind the viewer and from the loft opening high in the far wall; the corners are in deep shadow. Muted earthy palette: dark wood browns, wool greys, stone grays; no saturated colors, no glow.`

```
Interior of a storekeeper's private room behind the shop, tidy and mean. On the right in the foreground a plank desk with an open ledger, blank pages with no writing visible, and an unlit candle; a round log stool before it. In the left foreground two iron-bound chests, which stay exactly as they are. Behind them a narrow plank bed with a straw mattress and one good wool blanket, folded square. In the far left corner a rack of rough shelves with small sacks and plank boxes. Against the far wall a pole ladder leads up to a dark square opening into the loft above the wall plate. In the far right corner full linen sacks. Plank walls on squared posts, a low rubble sill, open rafters and the underside of shingles, a floor of worn planks. Everything is in its place and counted; nothing is decorative.
```

### J6 — The whole site from the fort's rim

Input: `refs/J6 site from the fort rim ref.png`. Save as `J6 site from the fort rim.png`.
Camera (4, 16, −26) → (−17, 1, −3), 45°.

```
View from high on a hill down onto the smithy and the company store beside a tall log wall, with the huts of the camp behind the wall. In the middle one joined range of buildings round a yard open toward the viewer: on the left the smithy with its open posts and one heavy rubble chimney; next to it the higher narrow gable of the loft over the cart passage, with its hoist beam; to the right the long low roof of the store ending in a lean-to porch toward the stone road. All roofs are shingled, mended with paler shingles, blackened round the chimney. In the yard: a grindstone by the smithy, a rack of iron bars and three bays of broken tools against the store's wall, a four-post ox-shoeing stall with rails and slings, a wooden water trough. On the left and in the foreground, plain weathered timber sheds of a timber yard with board roofs. The distant huts, towers, log walls and red flags stay exactly as they are. Ground: a black cindery patch round the smithy, brown trampled earth in the yard with two cart ruts coming out of the passage to the lane, dark churned mud at the stall, thin grass only along walls and the foot of the log wall.
```

### J7 — Night, from the wood road

Input: `refs/J7 night from the wood road ref.png`. Save as `J7 night from the wood road.png`.
Camera (−14.5, 1.8, 8.5) → (−17.5, 2.2, −1), 65°.

Replace the template's **sixth line** (`Overcast sky…`) with:
`Night, overcast, no moon showing. The only lights are one lantern hanging in the mouth of the covered passage, lighting a few metres of ground, posts and ladder in warm dull orange, and a faint red glow of dying embers on the ground of the yard beyond the passage. Everything else is in deep blue-grey darkness, the roofs black shapes against the sky. Muted palette; no saturated colors, no glow around objects.`

In the last line, remove `no fire, no lit lanterns, `.

```
View at night from a cart road at the closed back of a smithy and a company store. On the left the store's long blank plank wall on its rubble sill under a shingled roof; in the middle a covered cart passage between heavy posts, under the boarded gable of a loft; on the right the smithy's back wall of rubble under a plank gable, without any opening. A lit iron lantern hangs from the left post of the passage; behind it a ladder leads up into the dark loft. Through the passage, the yard and a far shed in darkness. A stone tower stands black far behind the roof on the left. Ground: packed earth with two cart ruts turning from the road into the passage, damp and dully shining under the lantern; coarse grass along the foot of both walls.
```

---

## Build brief (facts the build keeps)

World x, z in metres. Ground about y 0.3 west of x −18 and 0.0 east of it: no cut, the store takes one low step.

| Element | Where | Size |
|---------|-------|------|
| Workshop | x −27.5..−20.5, z −8.2..−1.9, floor y ≈ 0.3 | 7 × 6.3 m; open south and east on posts; eaves 3.0, ridge y ≈ 5.5 (north–south) |
| Hearth and chimney | (−24.7, −2.8) on the partition wall | 2.6 × 1.4 m bench, 0.85 m high; chimney top y ≈ 7.1 |
| Anvil (`SmithingStation_Anvil`) | (−23.1, −5.2) | On a stump, top of the stump y ≈ 0.86; free ground 1.2 m round it |
| Rainer's room | x −27.1..−20.75, z −1.7..1.2 | Door to the workshop at x −21.9..−20.9 |
| Passage | x −20.35..−17.15, z −4.6..1.75 | Clear width 2.5 m beside the ladder at least; headroom 2.9 m |
| Loft | Over the passage, floor y ≈ 3.15 | 3.2 × 6.3 m; walls 1.6 m, ridge y ≈ 6.05; hoist door 1.2 m south |
| Ladders | Passage foot (−19.75, −1); back room foot (−16.2, −1.3), opening z −1.85..−0.75 | About 2.8 m each |
| Back room | x −16.8..−12.1, z −3.95..1.35, floor y 0.3 | Door to the shop at z 0.05..1.05 |
| Shop | x −11.95..−6.25, same depth | Counter x −9.75..−9.1, z −3.9..0.2; door to the porch at z −1.75..−0.65 |
| Tool hatch | South wall, x −11.3..−10 | Counter board at y 1.25 |
| Porch | x −6..−3.8, z −4.2..1.6, deck y ≈ 0.16 | Lean-to 2.55–3.15 m |
| Court | x −20.5..−5, z −9..−4.7 | Iron rack (−15.7, −4.7), mending heap x −14.1..−11.6, ox stall (−8.3, −6.85) 3.4 × 2 m, grindstone (−19.65, −7.45), trough (−5.1, −7.3) |
| Charcoal bunker | (−28.05, −5.1), outside the west wall | 1.1 × 2.2 m, 0.95 m high |

**Constraints**
- Sites owns `TimberYard`: the build is a generated prefab in movable pieces, the graybox its fallback. The sawpit,
  seasoning shed, carpenters' shop and clamp under the same root stay as they are.
- Clear and on the NavMesh: the wood road (z 4–5, 3 m) and the commute; the Timberworks lane (z −10.5, 3.5 m) and its
  west leg (x −30); the inner gate's west leaf (−3.6..−3.2, z 5.8..8.8); the way round the store's porch.
- Doorways 2.1 × 1 m clear, steps under 0.3 m, both ladder ends within 0.6 m of the NavMesh.
- Moves with the build: the anvil station, both yard chests (into the back room, both owned by the Storekeeper), the
  brass scales (onto the counter), both NPCs' day spots, a bed and night spot for each. Removed: the chimney segment and
  bench of `Camp/Forge`, and from `Decor` the store's table, chair, bench and open barrel at (−5, 1).
- Restricted: Rainer's room (owner Rainer), back room and loft (owner Storekeeper) always; the shop 21–06. The anvil,
  the porch, the passage and the court never.
- Nothing on the north side gives a way over the inner palisade (z ≈ 9, top y ≈ 5.5): the roofs end at z 2.3.
- Night lights (`ClockNightLight`): hearth embers, passage lantern, porch lantern, a candle in each private room.
- Budget 60,000 triangles. The chest meshes (28,993 each at LOD0) are existing scene objects, counted apart.

**Ground brief**
- **Zone:** new `forge-court`, about (−30, −10)..(−3, 3). Trodden earth; no grass in the court; grass strips along the
  north walls and the bunker.
- **Stony / cindery:** the workshop's edge (−22, −8.5) r 2.5 and the bunker (−28.5, −5) r 1.5. Clinker and scale heaps
  are modelled into the forge piece (the ash and charcoal caps are full).
- **Worn lines:** wood road → passage → lane (−18.7, 4.5) → (−18.7, −10.5), 2.5 m; lane → anvil (−22, −10.5) →
  (−22.5, −7), 2 m; lane → hatch (−13, −10.5) → (−10.7, −5.2), 1.5 m; gate → porch step (−1, 5) → (−3.4, −1.2), 2 m.
- **Wet spots:** ox stall (−8.3, −6.8), trough (−5.1, −7.3), quench gutter at the forge's west wall (−27.9, −3.4).
- **Clutter:** none new (caps full: 1,178 of 1,196); an anchor only if a cap is raised.
- **Decal routes:** ruts wood road → passage → lane; prints gate → porch and lane → hatch; a puddle per wet spot; an ash
  patch at the forge. `MAX_DECALS` 262 → at most 285.

---

## Verdict log

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|----------------------------------------|
| J1 court from the lane | 2026-12-21 | Yes, sets the look | Tripo Studio, Nano Banana Pro, first pass, 0 credits. **Carry:** the layout as captured; grey shingles; vertical weathered boards over a rubble sill on the store; loft in vertical boards with a plain dark hoist door; posts nearest the hearth charred black; black clinker stopping in a clear edge where the brown mud starts; cart ruts from the passage; hoof-churned mud at the stall. **Ignore:** a second crate beside the mending heap; the red paint on the tools and bars; the small blue box under the grindstone; embers in the hearth by day. **Differs from the capture:** the hills and trees behind are gone; the workshop floor is flat stones, not cinders |
| J2 shop from the gate | 2026-12-21 | Yes | **Carry:** the porch as drawn (plank deck one step up, four squared posts, a lantern on the post by the door, bench right, cask, crate and sack left); dark posts showing between the wall boards; ledged plank door; tall grass and nettles along the sill, bare earth at the step; two cart ruts with puddles on the road. **Ignore:** the red-brown boards (J1's grey-brown is the colour); huge curled leaves on the ground; the rubble walls painted on the carpenters' shop. **Differs:** a door leaf where the capture had an open doorway (keep it, standing open by day) |
| J3 workshop | 2026-12-21 | Yes | **Carry:** hearth, hood and chimney in one rough rubble mass with a timber lintel; dead charcoal in the bed and loose heaps beside it; the plume of soot on the boards above; tongs on two pegged boards; a stone trough cut from one block; an iron-banded oak stump; black cinder floor, brown earth past the posts; green damp at the post feet. **Ignore:** the ring of small setts round the stump; the split logs under the hearth (it burns charcoal); the orange tone of the bellows; plaster on the left wall. **Differs:** the water cask stands in front of the door, as in the capture: the build moves it (below) |
| J4 shop interior | 2026-12-21 | Yes | **Carry:** the counter as a barrier from wall to walkway, scuffed boards under a thick worn top; sparse stock in three kinds (folded sacking, kegs and jars, boxes) with gaps; tools hung on a pegged rail; mud tracked in and stopping at the counter; thin daylight through the gable boards. **Ignore:** the terracotta red of the jars. **Differs:** the inside wall boards run lengthwise, those outside upright: the build uses upright boards on both faces |
| J5 back room | 2026-12-21 | Yes | **Carry:** the ladder to a framed dark opening above the wall plate; shelves with small sacks above and boxes below; plank bed with straw showing under one blanket; the two chests side by side; desk, ledger, candle dish, log stool; full sacks behind the desk. **Ignore:** the red-brown boards; the writing on the ledger; the blanket thrown, not folded |
| J6 site from the fort rim | 2026-12-21 | Yes, the layout | **Carry:** the range reads as one building with three roofs, the loft and chimney marking it from above; one shingle on all roofs, the porch included; the black patch from the forge to the iron rack, with a broken edge; ruts from the passage curving into the lane; stall and trough clear of the porch. **Ignore:** the deep wet mud between the porch and the stone road (it is the walk from the gate); the grey slab floor in the workshop (J3's cinders are kept) |
| J7 night from the wood road | 2026-12-21 | Yes | **Carry:** one lantern on the passage's left post is enough: it lights the ladder, the ruts and about 4 m of the store's wall; braces under the loft; two missing boards in the loft gable; a mended patch in the store's roof; long grass at both walls. **Ignore:** the hole left in the roof. **Differs:** the embers burn on the ground in the court. The real hearth faces the court and cannot be seen from the wood road: only its glow on the passage floor is possible |

J2–J7: Tripo Studio, Nano Banana Pro, the capture first and J1 second, one pass each, no retry, 0 credits (free counter 30 of
100 after J7).

### Answers to the eight questions

1. **Walls:** rubble for the forge's west and north walls and the hearth; upright grey-brown boards between dark posts on
   a rubble sill for the store, the loft and the partition (J1, J2, J7).
2. **Roofs:** the same grey shingle everywhere, porch included, with one or two mended patches (J1, J6, J7).
3. **Loft gable:** upright boards with two gaps on the road side; a plain dark hoist opening, a beam, a rope and a hook
   on the court side (J1, J7).
4. **Soot:** the hood, the boards and rafters above the hearth, the post nearest it; the outside of the roof stays grey
   (J1, J3).
5. **Shop:** half-stocked shelves behind a long counter; reads as a store, not cosy (J4).
6. **Court:** both read from the lane; bars and tools in rust brown and grey, no red (J1).
7. **Ground:** black cinders in the workshop and about 2 m out, to the iron rack, ending in a broken edge (J1, J3, J6).
8. **Night:** one passage lantern is enough from the wood road; the ember glow is a hint, not a second light (J7).

### Build plan (agreed by the user on 2026-12-21)

- **Pipeline:** generated prefab in movable pieces, seated by Sites in place of the two graybox buildings with the graybox
  as fallback (the Stoneworks model), plus a place command for the NPCs, beds, chests, anvil station, scales, ladders and
  restricted areas (the canteen model).
- **Pieces (12):** `Range` (forge, passage, loft and store in one, since they share walls and roofs, with hearth, counter,
  shelves, beds, desk and both ladders); `AnvilStump`, `Workbench`, `Grindstone`, `CharcoalBunker`, `IronRack`,
  `MendingHeap`, `OxStall`, `OxTrough`, `PassageCrate`, `PorchGoods`, `PorchBench`.
- **Corrections to the captures:** the workshop's water cask moves off Rainer's door to the partition's hearth side; the
  shop's inner boards run upright.
- **Ground:** as in the ground brief, the cinders reaching the iron rack; no deep mud on the walk from the gate to the
  porch; one zone, four worn lines, three wet spots, no new clutter, at most 23 decals.

---

## As built

**Built on 2026-12-22** as planned: 12 movable pieces, 59,627 triangles of model (about 66,000 with the two lanterns' kit
meshes). Captures: `Artworks/Starting area/Camp/Forge and store/built/`. Pipeline and contract:
`Prefabs/World/ForgeStore/CLAUDE.md`.

**Differs from the artworks and the brief:**

- The counter is 0.4 m shorter: the way behind it was too narrow for the NavMesh.
- The loft floor is 0.2 m higher and both ladders stand upright, for the climb system.
- **The hearth burns by day** (user, 2026-12-22): a fire from 6 to 21 while Rainer works, embers at night. J1 and J3 show it
  dead by day, and with every light off the workshop was very dark at noon. The shop and the private rooms still are.
- The ground is drier and paler than J1 and J6. The cinders are part of the pieces and end 0.2 to 0.4 m past the workshop:
  the black apron out to the iron rack (J1, J6) is not built, and there is no charcoal litter or ash mark (the clutter caps
  are full).
- Ground data: zone `forge-court`, lines `forge-passage`, `forge-workshop`, `forge-hatch`, `forge-porch`, nine spots (four
  trodden ones more than the brief, to keep grass off the ox stall, the racks and the middle of the court), 17 decals.
- The passage is 2.4 m clear in a straight line, 2.6 m beside the ladder (brief: 2.5 m).
