# Timber Yard Concepts — reference captures, prompts, build brief

> Read when generating or judging a timber yard / sick house artwork (U1–U7), or before building the site. Art rules these
> prompts follow: `Art/ART_DIRECTION.md`; camp rules: `CLAUDE.md` (this folder); ground: `GROUND_CONCEPTS.md`. Spec:
> `spec-area-1-timber-yard`. Captures: `Artworks/Starting area/Camp/Timber yard/refs/`.

Before: a graybox yard inside the wood gate (`Area1_Blockout/TimberYard`): a shop, a seasoning shed, a sawpit, a charcoal
clamp, log piles and carts of plain boxes on grass. The forge and store under the same root are finished and stay.

---

## The place

- **Story.** The sawyers built this yard from their own offcuts: sturdier than the huts, plainer than the warehouse. When
  the Company's barber-surgeon left to run the gang, nobody replaced him. The carpenter already had the saws and the bench,
  so he sets the bones now. He also makes the crutches and the coffins.
- **Saw stage.** Under the bank, by the wood gate. The gate road stands 1.3–1.6 m over the yard, so logs roll from it up
  a short skid onto a deck, and the lower sawyer works under it instead of in a pit. The deck is the yard's high point.
- **Carpenters' shop.** On the wood road: a bay open to the road (coffin on trestles, cart wheel, crutches), a closed tool
  room beside it.
- **Drying shed.** Along the lane: planks stacked on stickers under a roof without walls.
- **Sick house.** A porch on the yard, a ward with four cots and a hearth, a treatment room with a medicine cupboard and
  the healer's bed. Its back door gives on the dead-house: the way out nobody mentions.
- **Dead-house.** A lean-to in the pocket behind: plain coffins, numbered stakes, a handcart.

## What the artworks should settle

Answer these from the results, in the verdict log.

1. **Walls**: how rough the boards are (sawn planks, waney offcuts, or both), and whether the sick house is better or
   worse built than the shop.
2. **Roofs**: shingles, long boards, or slabs with the bark on, and whether the lean-tos differ.
3. **Saw stage**: how the frame, the slot and the log's fixing look; how heavy the skid is.
4. **Ward**: how clean it is, and whether it reads as care or as a place people are put.
5. **Dead-house**: how plainly the coffins show, from the yard and from the back door.
6. **Sawdust**: how far it spreads from the stage and the hewing block, and its colour once wet.
7. **Bank**: how the steep earth bank behind the stage meets the yard.
8. **Night**: whether the porch lantern and the brazier are enough to find the ward.

---

## How to generate

1. Input image: the view's capture in `refs/` (1920 × 1080). Image-to-image, composition kept, 16:9.
2. Prompt: the **template** below with the view's paragraph in place of the `{VIEW}` line. ("Edit the input image" holds the camera better than "Repaint": `meshy-mcp.md`.)
3. Save beside the `refs` folder under the name given (`Artworks/Starting area/Camp/Timber yard/`).
4. Generate **U1 first** and judge it: it sets the look. Then give the accepted U1 as a second reference image to every
   later view and append this sentence to the template's second line:
   `The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout.`
   The second line then opens with `Edit the first input image:`, and U1's own mistakes are named after the sentence:
   `In the second image only, do not copy: the orange-brown new-looking wall boards, the glass-like window, the tall yellow-green grass, the orange sawdust, the lantern standing on the floor. All wall boards are old, grey-brown like the posts, rough and uneven in width.`
5. **U4 is an interior and U7 is the night view**: each replaces the template's light line, as given under the view.
6. Fill the verdict log.

Finished objects in the captures: the log palisade, the forge, the store and the garrison's houses, the stone keep, the
wood gate's chopping block with its axe. Every smooth single-coloured shape is a placeholder:

| Placeholder | Stands for |
|-------------|-----------|
| Mid-brown walls and floors | Plank walls and floors |
| Flat grey-brown slabs | Roofs |
| Light grey boxes | Rubble: sills, hearth, chimney |
| Bright orange shapes | Carpentry: posts, deck, steps, skid, porch, benches, trestles, cots, crutches, cart wheel, handcart |
| Pale yellow boxes | Sawn planks and the hewn beam; the dead-house's stakes |
| Pale yellow cylinders | Casks |
| Very dark red-brown cylinders | Logs with their bark, the hewing block |
| Purple boxes | Coffins |
| Dark red shapes | Iron: the saw blade, the brazier |
| Pale cream mounds | Sawdust and chips |
| Off-white shapes | Bedding; strips of washed bandage |
| Blue-green cylinders | Clay medicine jars |
| Small bright yellow boxes | Lanterns, the candle |
| Black surfaces | The hearth's mouth; the tool room's shutter |

---

## Template (same for all seven views)

Keep every line **verbatim**; only `{VIEW}` changes (and the light line and the last line for U4 and U7).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Edit the input image: keep exactly the same framing, camera height, perspective and outlines, so that laid over the input every edge would match. Keep the position, size and proportions of every structure exactly as they are. Keep the shapes of the terrain and the trees, and repaint their surfaces; ignore the hard cast shadows of the input. The walls of upright sharpened logs, the shingled timber houses and the stone tower are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole, cylinder and mound is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No bright orange, purple, yellow, red or blue-green surface may remain anywhere: every one becomes real weathered wood, iron, stone, clay or cloth. Do not add, move or remove buildings. Add no object where the input shows none.
{VIEW}
The place is the sawyers' yard of a trading company's labour camp, built by the sawyers themselves from their own offcuts: sturdy, plain and patched. The mid-brown walls are rough sawn planks of uneven width, some with the wavy edge of the tree left on, nailed upright on squared posts over a low sill of grey rubble. The flat grey-brown slabs are roofs of split wooden shingles, grey, weathered and mended, sagging a little. The light grey shapes are rubble masonry: rough grey stones of many sizes in uneven courses with wide joints of earth and lime. The bright orange shapes are heavy carpentry: squared and round timbers, grey-brown, pegged and bound with iron straps. The very dark red-brown cylinders are felled logs with their bark on and pale sawn ends. The pale cream patches are damp sawdust and wood chips trodden into the ground. The steep slope behind the yard is a bank of dark earth with roots, stones and coarse grass. Every other placeholder is named in the view description above.
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Litter lying flat on the ground: pale wood chips and curls of bark near cut wood, scattered straw, grey ash and charcoal round a fire, small stones, a few twigs. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: weathered wood browns and greys, stone grays, dull greens, earth browns; no saturated colors, no glow.
No brick, no plaster, no half-timbered infill, no glass, no towers added, no arches, no columns, no carved ornament, no signboard, no lettering, no numbers, no crosses, no banners, no flags, no heraldry, no blood, no bones, no skulls, no bodies, no metal machinery, no waterwheel, no circular saw, no cobblestones, no paving, no laid gravel paths, no stepping stones, no flowers, no lush green, no snow, no fire, no lit lanterns, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

Props are named **only in the view paragraphs that show them** (`meshy-mcp.md`: every object a prompt names gets painted).
The ground paragraph is `GROUND_CONCEPTS.md`'s, verbatim.

---

## Views

Camera poses are for the built captures (position → look-at point, vertical field of view).

### U1 — The yard from the lane side (the look-setting view)

Input: `refs/U1 yard from the lane side ref.png`. Save as `U1 yard from the lane side.png`.
Camera (−37.4, 2.5, −5) → (−45.8, 1.5, −9.6), 75°.

```
Eye-level view across a working timber yard under a high bank topped by the log wall. On the left a long low plank house with a deep porch on its whole front: a worn plank deck on short posts with one low step, four squared posts, the shingled roof running down over it. In the house wall a wide unglazed window opening, a plain dark doorway, an unlit iron lantern hanging from the post beside it, a plank bench against the wall and one wooden crutch leaning next to it. In front of the porch an unlit iron fire basket on the ground, rusty and cold. In the middle a squared beam lying on two trestles, half hewn, one side still in bark, with wood chips under it, and a chopping block beside it. Behind it a low stack of felled logs along the foot of the bank. On the right the corner of a tall timber saw stage: heavy posts, a plank deck at the height of a man's head with a light roof over it, and steep plank steps coming down into the yard. In the right foreground a log lying on the ground, worn smooth on top as a seat, beside the plank wall of the carpenters' shop. Ground: trampled brown earth in the middle of the yard, a worn line from the porch step to the steps and one toward the viewer; damp sawdust and chips round the beam and at the foot of the steps; mud along the edge of the porch roof; coarse grass only at the foot of the walls and of the bank.
```

### U2 — The saw stage from the wood gate

Input: `refs/U2 saw stage from the gate ref.png`. Save as `U2 saw stage from the gate.png`.
Camera (−44.4, 2.7, 5.6) → (−49.2, 2.2, −2.2), 68°.

```
View from a cart road just inside a camp gate, down onto a timber saw stage standing below the road's edge. The stage is a heavy open frame of squared posts carrying a plank deck level with the road, under a light single-pitch shingled roof. On the deck a thick log half sawn into planks along its length, wedged and held by iron dogs, with a long two-man frame saw standing upright in the cut, its blade going down through a slot in the deck. In front, two round skid timbers climb from the road's edge onto the deck and a felled log with its bark on lies across them, ready to be rolled up. Under the deck, in shadow, a heap of pale sawdust. In the foreground a chopping block with an axe in it, which stays exactly as it is, and behind it a plain board of rough planks on two posts, bare. On the left the plank gable of the carpenters' shop under its shingled roof, with three long fresh-cut planks leaning against it. Ground: the road is dark packed earth with two cart ruts, torn and scraped where logs have been dragged to the skid, with loose bark; the road's edge falls off in a rough earth slope with stones and roots; sawdust and mud below.
```

### U3 — The shop from the wood road

Input: `refs/U3 shop from the wood road ref.png`. Save as `U3 shop from the wood road.png`.
Camera (−36.8, 1.9, 7.2) → (−38.8, 1.9, −1), 78°.

```
Eye-level view from a cart road of a long carpenters' shop under one shingled roof. Its left half is a bay open to the road between three heavy squared posts, with an earth and plank floor on a low rubble sill; its right half is a closed room of rough upright planks with one small shuttered window opening. In the open bay a plain narrow coffin of raw planks, unfinished and without its lid, lies on two trestles; behind it a heavy workbench against the back wall, a few wooden crutches leaning in a row beside it, and a doorway through to the yard; at the left a wooden cart wheel leans inside the low side wall, and two casks stand near the front post, from which an unlit iron lantern hangs. Against the closed room, long sawn planks lean on the wall. On the right, further back, the roof and deck of a timber saw stage with a log on its skid, and a chopping block with an axe, which stays as it is. On the left the finished houses of the camp stay exactly as they are. Ground: the road is dark packed earth and small stones with two cart ruts; pale shavings and chips swept out of the bay onto the road's edge; coarse grass and weeds along the sill of the closed room.
```

### U4 — The ward

Input: `refs/U4 ward ref.png`. Save as `U4 ward.png`.
Camera (−43, 2.5, −12.75) → (−40.4, 1.2, −16.8), 80°.

Replace the template's **light line** (`Overcast sky…`) with:
`Interior, dim: cold grey daylight falls in from the doorway and a wide window opening behind the viewer, the far corners stay in shadow. Muted earthy palette: dark wood browns, linen and wool greys, stone grays; no saturated colors, no glow.`

```
Interior of a labour camp's sick ward, one plain plank room seen from its door. Four low wooden cots: one in the left foreground, three side by side against the far wall, each a rough plank frame with a straw mattress and one thin grey wool blanket, all empty, none alike. On the left wall a raised hearth of grey rubble with a black mouth, cold, with ash in it, and above it a pole on which long strips of washed linen hang to dry. On the far wall, above the cots, a plank shelf with four small clay jars. In the middle of the floor a wooden stool with an unlit candle in an iron dish on it. At the right a plain doorway in a plank partition leads to another room, dark. Rough plank walls between squared posts with thin gaps of daylight, open rafters and the underside of shingles, a floor of wide planks scrubbed pale in the middle and dirty along the walls, mud tracked in from the door. Poor, swept, cold: someone looks after it with very little.
```

### U5 — The dead-house

Input: `refs/U5 dead-house ref.png`. Save as `U5 dead-house.png`.
Camera (−47.4, 2.2, −14.3) → (−47.6, 1.4, −21), 62°.

```
View along a narrow back passage between the end wall of a plank house and a steep earth bank. In the house wall on the left, near the viewer, a plain back doorway standing open. At the end of the passage a low lean-to shed of rough planks with a single-pitch shingled roof and a wide doorway, its plank door standing open against the left side. Inside, in shadow, three plain narrow coffins of raw planks, two of them stacked, all closed. Leaning in a row beside the doorway, six thin bare wooden stakes as tall as a man's chest, with a few cut notches near the top. In the right foreground a long two-wheeled wooden handcart, empty, its two shafts resting on the ground toward the viewer. Ground: damp dark earth that never dries, two narrow wheel ruts and a worn line from the back doorway to the shed, dead leaves and moss along the foot of the bank, nettles and coarse grass at the wall feet. Quiet, plain, out of sight; nothing macabre.
```

### U6 — The whole site from the fort's keep

Input: `refs/U6 site from the fort keep ref.png`. Save as `U6 site from the fort keep.png`.
Camera (−3.8, 26.8, −26.4) → (−42.5, 1, −8.5), 36°.

```
View from a high tower over the roofs of a camp to a timber yard tucked under a bank and a long log wall. The big shingled houses in the foreground, the houses and huts at the right, the log walls and the forest stay exactly as they are. In the middle, four new roofs of grey shingles round a small yard: a house with one rubble chimney nearest the big roofs, a long carpenters' shop along the cart road at the right with one end open between posts, a small open shed with stacks of sawn planks, and at the back by the gate a saw stage, a plank deck on posts under a single-pitch roof with steps down to the yard. Between them a squared beam on trestles, a stack of logs at the foot of the bank and a log seat. The new roofs are lower and rougher than the big houses' roofs, mended with paler shingles. Ground: brown trampled earth over the whole yard, pale with sawdust round the saw stage and the beam, two cart ruts on the road from the gate, thin grass only along walls and at the foot of the bank.
```

### U7 — The porch at night

Input: `refs/U7 porch at night ref.png`. Save as `U7 porch at night.png`.
Camera (−39.6, 1.95, −5.4) → (−43, 1.7, −12.6), 72°.

Replace the template's **light line** (`Overcast sky…`) with:
`Night, overcast, no moon showing. The only lights are one iron lantern hanging from a porch post beside the doorway, the faint light of a single candle inside the house, and a low bed of red embers in an iron fire basket in the left foreground; each lights only a few metres in warm dull orange. Everything else is in deep blue-grey darkness, the roofs black shapes against the sky. Muted palette; no saturated colors, no glow around objects.`

In the last line, remove `no fire, no lit lanterns, `.

```
View at night across a timber yard to a low plank house with a deep porch: a worn plank deck with one low step, four squared posts, a shingled roof running down over it, a rubble chimney behind. A lit iron lantern hangs from the post by the open doorway; through the doorway and a wide unglazed window opening the dim inside of a plain room, a corner of a shelf with small clay jars. On the porch a plank bench and one wooden crutch leaning on the wall. In the left foreground an iron fire basket with low embers; behind it the corner of an open shed with stacks of sawn planks on spacers, and a cask at the house corner. In the right foreground a squared beam lying on two trestles with chips and sawdust under it, and the edge of a chopping block. At the far right a stack of logs in the dark at the foot of a high bank with the log wall on top. Ground: trampled earth, damp and dully shining near the lantern, sawdust round the trestles, a worn line to the step.
```

---

## Build brief (facts the build keeps)

World x, z in metres. Ground flat at y 0.3 (east of x ≈ −41) to 0.64 (west): no cut. Sizes are the captures'.

| Element | Where | Size |
|---------|-------|------|
| Saw stage | x −52.5..−46, z −5..0.6, deck y 2.6 | Deck 6.5 × 5.6 m; slot x −51.6..−47.2, z −2.4..−1.7; roof y ≈ 4.5 (west) to 5.4 (east) |
| Skid | x −49.3 and −46.9, z 3.4 → 0.4 | From the road (y ≈ 1.75) to the deck |
| Stage steps | x −47.3..−46.1, z −5 → −7.3 | Eight or more risers under 0.3 m |
| Carpenters' shop | x −44..−33.8, z −4..1.5, floor y 0.55 | 10.2 × 5.5 m; eaves 3.35, ridge 5.6 (east–west) |
| Tool room | x −44..−39.6 | Door to the bay z −1.6..−0.5; shutter on the road |
| Shop bay | x −39.6..−33.8 | Open to the road; yard door x −38.4..−37.2; coffin (−37.7, −0.6), bench on the south wall |
| Drying shed | x −37..−32.3, z −14.2..−7.7 | Posts, eaves 2.95, ridge 4.55 (north–south); four plank stacks |
| Sick house | x −46.5..−38.5, z −18.3..−12.3, floor y 0.85 | 8 × 6 m; eaves 3.55, ridge 5.75 (east–west); chimney at the east wall, y 6.9 |
| Porch | same x, z −12.3..−10.5 | Deck at the floor's height, one step at (−42, −10.3) |
| Ward | x −43.3..−38.5 | Door x −42.6..−41.4; window x −40.6..−39.6; hearth (−39.1, −15.3); four cots |
| Treatment room | x −46.5..−43.3 | Door to the ward z −15.6..−14.5; back door in the west wall z −17.7..−16.6; table, cupboard, healer's bed |
| Dead-house | x −49.1..−45.9, z −23.8..−19.2 | Lean-to 2.7–3.3 m, doorway north x −48.3..−46.7 |
| Yard | x −46..−38, z −10..−4.5 | Beam on trestles (−43.6, −7.9), hewing block (−43.6, −6.2), log seat (−40.8, −5), brazier (−39.3, −8.8), log stack x −52.5..−49.8, z −13.4..−8.2 |

**Constraints**
- Sites owns `TimberYard`: the build is a generated prefab in movable pieces, the graybox its fallback. `ForgeStore` under
  the same root stays as it is.
- Clear and on the NavMesh: the wood road; the lane at x −30 (nothing past x −31.75); the wood gate's way; the garrison's
  walls and second gate; the gap between shop and shed (≥ 3 m); the passage to the dead-house (≥ 1.2 m beside the handcart).
- Doorways 2.1 × 1 m clear, steps under 0.3 m: the porch, the back door and the dead-house get steps where the floor asks.
- Neighbour roofs: the staff house's north roof edge is at z −19.3, its chimney foot at z −18.9 (x −45.6..−32.5). The sick
  house's back eave and the dead-house's east wall must stay clear of both.
- The deck and the roofs give no way onto the bank's top or over the palisade.
- Moves with the build: both sawyers' work spots (one on the deck, one under it or at the hewing block), `Seat_Shelter_Log`,
  the wood gate's `Block` to about (−45.6, 2.6). Removed: the charcoal clamp, the carts, the old log piles.
- Restricted (the Company's): the treatment room always, the tool room 21–06. The back door opens into the treatment room.
- Night lights (`ClockNightLight`): porch lantern, ward candle, brazier, shop lantern.
- Budget 60,000 triangles.

**Ground brief**
- **Zone:** new `timber-yard`, about (−54, −24)..(−31.5, 2). Trodden earth; grass at wall feet, the bank's foot, the shed's
  back.
- **Worn lines:** lane → yard → porch step (−31, −5.8) → (−38, −6) → (−42, −9.8), 2.2 m; porch → stage steps (−42, −9.8) →
  (−46.7, −7.8), 1.5 m; yard → shop door (−40, −6) → (−37.8, −4.4), 1.5 m; back door → dead-house (−47.2, −17.1) →
  (−47.5, −19.5), 1.2 m; yard → passage (−45, −9.5) → (−47.8, −12) → (−47.6, −16.5), 1.5 m.
- **Wet spots:** the porch's drip line (−40, −10), the dead-house door (−47.5, −18.8), under the skid (−48, 1.2).
- **Clutter:** chips and bark at the saw stage, the beam and the wood gate's block (caps 32 → at most 60 each).
- **Decal routes:** ruts from the gate to the skid; handcart ruts in the passage; prints lane → porch and porch → stage; a
  puddle per wet spot; an ash mark at the brazier. `MAX_DECALS` 300 → at most 325.

---

## Verdict log

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|----------------------------------------|
| U1 yard from the lane side | 2026-12-23 | Yes, sets the look (user) | Tripo Studio, Nano Banana Pro, first pass, 0 credits. **Carry:** the capture's layout and camera; grey mended shingles; heavy grey posts and porch deck; upright boards on a low rubble sill; the bank as dark earth with roots, stones and grass on top; sawdust and chips in one heap under the beam, thin beyond it; a worn earth yard with grass only at the walls. **Ignore:** the orange-brown, even, new-looking boards (the posts' grey-brown is the colour, with uneven and waney boards); the glazed look of the window; the tall yellow-green grass; the stool behind the bench; the orange sawdust. **Differs from the capture:** the lantern stands on the porch floor instead of hanging from the post; the yard's far steps lost their treads |
| U2 saw stage from the gate | 2026-12-23 | Yes | **Carry:** a heavy braced frame with iron straps at the posts; the log half sawn, held by iron dogs, a frame saw left in the cut; dark skid timbers; a pale buff heap of sawdust under the deck, thinning out over 2 m; bark flakes and two deep ruts on the road; dark grey boards. **Ignore:** the second log pile and the stone wall behind the stage. **Differs from the capture:** the camera is higher and closer, the gate's logs are gone, and the saw lies along the log: in the build the blade goes down through the slot |
| U3 shop from the wood road | 2026-12-23 | Yes | **Carry:** the whole layout; upright grey-brown boards; plank floor in the bay on a low rubble sill; ledged shutter; coffin of raw pale planks on trestles; chips swept out onto the road. **Ignore:** a second wheel outside the post; the lantern's modern shape; the deep puddles; tall yellow grass. **Differs:** the coffin has its lid on |
| U4 ward | 2026-12-23 | Yes | **Carry:** wall boards with thin gaps of daylight; low cots with straw showing under one grey blanket; rubble hearth with a stone lip; washed strips on a pole over it; floor scrubbed pale in the middle, mud along the walls. **Ignore:** the second shelf of jars; the terracotta red. **Differs:** nothing that matters |
| U5 dead-house | 2026-12-23 | Yes | **Carry:** the lean-to against the bank; an open ledged door; coffins half lost in the dark; bare notched stakes; a two-wheeled handcart; nettles and roots on the bank; two narrow ruts. **Ignore:** the sick house's boards laid flat (all the other views have them upright). **Differs:** the coffins stand in three places, one stacked |
| U6 site from the fort keep | 2026-12-23 | Yes, the layout only | **Carry:** four roofs lower and rougher than the garrison's; one shingle everywhere; the stage's flat roof marks the gate from above. **Ignore:** the hole in the sick house's roof; the placeholders left unpainted (beam, planks, logs, casks); the grass still in the yard |
| U7 porch at night | 2026-12-23 | Yes | **Carry:** the porch lantern lights the door, the deck and the step, and is enough to find the ward; the brazier's embers are a second, weaker pool. **Ignore:** the unlit inside of the house (the candle belongs there); the missing shingle; the big curled leaves |

U2–U7: Tripo Studio, Nano Banana Pro, the capture first and U1 second, one pass each, no retry, 0 credits (free counter 82 of
100 used after U7). Tripo's downloads are WebP files named `.png`: they were converted to real PNG.

### Answers to the eight questions

1. **Walls:** upright sawn boards of uneven width, grey-brown, dark posts showing at corners and openings, a few waney
   edges. The sick house is built like the shop: same hands, same offcuts (U2, U3, U7).
2. **Roofs:** the camp's grey shingle on all five, lean-tos included, with a few mended patches and no holes (U1–U3, U7).
3. **Saw stage:** a braced post frame with iron straps, two dark skid timbers, the log held by iron dogs, the frame saw
   standing in the slot (U2).
4. **Ward:** poor but swept: floor pale in the middle, mud at the walls, clean linen over a cold hearth (U4).
5. **Dead-house:** the coffins are seen only from its doorway; from the yard only the handcart and the stakes show (U5).
6. **Sawdust:** pale buff, in a heap under the stage and thin to about 2 m; chips under the beam and at the shop's bay.
   Never orange (U2, U3).
7. **Bank:** dark earth with roots, stones and coarse grass on top, nettles at its foot (U1, U2, U5). The terrain texture is
   stretched there today.
8. **Night:** the porch lantern is enough; the brazier is the second light (U7).

### Build plan

*Decided by the user on 2026-12-23: verdicts, answers and plan as proposed ("Commit, then build").*

- **Pipeline:** generated prefab in movable pieces, seated by Sites in place of the graybox with the graybox as fallback
  (the Stoneworks model), plus a place command for the two work spots, the log seat and the restricted areas (the forge's).
- **Pieces (20):** `SawStage` (frame, deck, roof, steps, half-sawn log, sawdust heap), `Skid`, `CarpentersShop` (with tool
  room, benches), `ShopCoffin`, `ShopWheel`, `ShopCrutches`, `ShopCasks`, `LeanPlanks`, `BlankBoard`, `DryingShed` (with its
  stacks), `SickHouse` (porch, ward, treatment room, hearth), `PorchBench` (with the crutch), `RainCask`, `DeadHouse` (with
  its coffins), `Stakes`, `Handcart`, `LogStack`, `HewingBeam`, `HewingBlock`, `Brazier`.
- **Workers:** one sawyer chops at the hewing block, the other at the beam. Nobody works the saw: there is no sawing clip.
- **Cots and the healer's bed are dressing:** nobody sleeps in them until the healer's spec.
- **Bank:** painted as earth inside the zone, and one more piece, `BankRocks`: about six kit rocks at its foot, where the
  stretched texture shows most. No terrain change.
- **Ground:** as in the ground brief; chips and bark caps 32 → at most 60, at most 25 decals (`MAX_DECALS` 325).
- **Budget:** 60,000 triangles with the rocks.

---

## As built

**Built on 2026-12-23** as planned: 21 movable pieces (the plan's 20 and `BankRocks`), 45,956 triangles of model and 7,128 of
kit rock. Captures: `Artworks/Starting area/Camp/Timber yard/built/` (U1–U6 by day, U3, U4 and U7 at 23:00, a top-down).
Pipeline and contract: `Prefabs/World/TimberYard/CLAUDE.md`.

**Differs from the artworks and the brief:**

- The wood gate's `Block` stands by the north post, 5 m from its old place, not 2 m: the skids took that place, and beside them it
  stood in the way into the yard.
- The tally board and the leaning planks stand 0.3–0.4 m further east: the way in between the skids and the shop is 1.3 m wide.
- The coffin on its trestles stands 0.8 m further east than first drawn: it blocked the tool room's door. The hewing beam is
  shorter and further from the shop, to keep the way in from the road.
- The stage's steps are nearer the middle of its side: the corner post stood in front of them.
- Blankets are lighter than the camp's grey wool, which reads black indoors.
- The treatment table stands lengthways: across the room it cut the way from the ward to the back door.
- The porch has one step: it stands 0.45 m over the yard.
- Nobody works the saw or the ward (no sawing clip, no healer yet).

**Ground:** zone `timber-yard`, packed earth with trodden lines (`timber-porch`, `-stage`, `-shop-door`, `-road`, `-passage`,
`-dead-house`), three wet spots, two trodden ones between the workers. Prints to the porch and the stage, ruts at the skids,
handcart ruts in the passage, a puddle per wet spot: 14 decals. No stones or pebbles are scattered (`clutter: false`), so none
is taken from the rest of the camp. Chips and bark lie by the beam, the block, the logs, the stage and the bay (caps 60 each; the
user raised the camp's limit to 1,260); most of the litter is modelled in the pieces. The bank's foot was painted as earth by hand, because the painter keeps rock on
slopes.
