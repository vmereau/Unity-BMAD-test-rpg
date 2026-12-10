# Cave Concepts — reference captures, prompts and build brief

> Read when generating or judging a spider cave artwork (V1–V7), or before building the cave.
> Art rules these prompts follow: `Art/ART_DIRECTION.md`; ancient-civilization status (open, pack pieces as
> placeholders): `../ANCIENT_CIVILIZATION.md`; the cave's tools and data: `Editor/World/CLAUDE.md` → Wilds.
> Spec: `spec-area-1-spider-cave`.

The spider cave lies under the scarp of the quarry road wilds (`Area1_Blockout/Cave`, mouth at (120, −112)). Before
this pack it was a graybox: a grey Blender shell (stream tunnel, a 14 × 12 m chamber with a spring pool) and flat
boxes for the ancient part (a cut block with a slot 4 m over the chamber floor, a chimney ramp to the scarp top by
the Tooth). Captures of that state: `Artworks/Starting area/Cave stream/views/` C5–C11. This pack fixes the look
before the build: seven captures with temporary massing shapes, one image-to-image prompt per capture, and the facts
the build must keep.

---

## The place

- **Who made it.** The ancients cut a junction into the rock: one passage north (the slot and the chimney), one east
  to a room. Long after, the stream hollowed the rock under the junction until its floor fell in. The cut stone never
  wore; the natural rock round it did.
- **The chamber** (natural). About 20 × 16 m, the vault up to 9 m. The stream runs through it from a spring pool in
  the south-east to the tunnel and out of the mouth. Wet rock, gravel bars, silt.
- **The cut face.** Two cut blocks stand out of the north wall, side by side. The west one holds the slot (floor 4 m
  over the chamber); the east one holds a doorway 3 m over the floor, on a broken stub of floor. Between the slot's
  edge and the stub is the gap the junction left: a jump.
- **The collapse field.** Under the gap, what fell: floor slabs, pillar drums, a lintel, half sunk in silt, the
  stream finding its way round them.
- **The corridor and the room** (ancient). Behind the door a passage turns east into a room of 6 × 7 m with an
  inscribed wall, a plinth, and a breach in its floor where the rock under it gave way.
- **The pool gallery** (natural). A low passage behind a rib of rock along the chamber's east side, under the room's
  breach: the way back down.
- **The alcove** (natural). A web-choked pocket in the south, the brood mother's.
- **Later hands.** Runaways put a rope and timber steps in the chimney. Then the spiders came.
- **Light.** Daylight from the mouth, and a cold shaft down the chimney onto the cut face. The room, the gallery and
  the alcove are dark: a torch matters.

## What the artworks should settle

Judge these on the results and write the answers in the verdict log: they decide what is modelled and dressed.

1. **Ancient stone against natural rock:** how the cut blocks differ from the cave wall (colour, flatness, joints or
   none), and how the pack's stone plates read in that role.
2. **The collapse field:** how much rubble before the chamber stops reading as a natural cave.
3. **Webs:** how dense, and where (alcove only, or strands across the vault).
4. **The door and its stub:** how broken the stub is, whether the doorway keeps a frame.
5. **The room:** the inscribed wall (cut lines, how worn), the plinth, how the breach reads as a way down.
6. **Light:** how strong the shaft on the cut face is, and whether the door reads without it.
7. **The mouth:** which rocks hide the stepped columns over the arch, and how dark the opening is from outside.
8. **The chimney exit:** cut stone flush with the ground, or a low kerb.

---

## How to generate

1. Give the tool the capture as the **input image** (`Artworks/Starting area/Cave/refs/<name> ref.png`,
   1920 × 1080). Image-to-image, keeping the composition.
2. Build the prompt: copy the **template** below and paste the view's paragraph in place of the `{VIEW}` line.
3. Save the result beside the `refs` folder under the name given (`Artworks/Starting area/Cave/`).
4. Generate **V1 first** and judge it before the others: it sets the look the rest must match. If the tool takes a
   second reference image, add the accepted V1 to every later view and append this sentence to the template's second
   line:
   `The second image is a material and construction reference only: copy its rock, cut stone and details, never its camera or layout.`
   If V1 holds an object the model made up, regenerate it before using it as a reference.
5. **V5 and V6 are exteriors** and **V1b is the torch view**: each replaces the template's fifth line, as given
   under the view. V1b uses V1's capture.
6. Fill the verdict log at the end.

In every capture the terrain, the trees, the water of the stream outside, the rope and the spiders are real. Every
smooth single-coloured shape is a temporary massing placeholder, by colour:

| Placeholder | Stands for |
|-------------|-----------|
| Smooth mid-grey vault, walls and floor | The natural cave: water-worn rock, the floor of rock, gravel and silt |
| Dark grey rounded shapes | Natural rock: the rib along the east side, boulders, the rocks over the mouth |
| Pale grey-blue flat blocks and slabs | Ancient cut stone: the two blocks of the cut face, the stub, corridor and room, the plinth |
| Pale grey-blue tilted slabs and cylinders on the floor | The fallen junction: floor slabs, a lintel, pillar drums |
| Dark grey-green panel | The inscribed wall |
| Black rectangles | Openings: the doorway, the breach in the room's floor |
| Flat blue | Water: the channel and the spring pool |
| Off-white sheets | Spider webs |
| Pale yellow balls | Spider egg sacs |
| Light orange-brown poles and boards | The runaways' rope and timber steps |

The shell in the captures is a temporary enlarged one; in V3 and V4 it is hidden so the room shows alone. In V7 the
ground and the top of the vault are cut away at y 14.6.

---

## Template (same for all views)

Keep every line **verbatim**; only `{VIEW}` changes (and the fifth line for V1b, V3–V7). Webs, egg sacs, the rope and the
timber steps are named only in the views that show them (V6, V7): the first V1, generated with all of them in the
template, got ropes, planks, webs and an egg sac painted where the capture had none (meshy-mcp.md → *Image to image*).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every shape exactly as they are. The spiders and, outdoors, the terrain's shape and the trees are finished: keep them where they are and repaint their surfaces. Every smooth single-coloured surface, block, slab, cylinder, panel and ball is a placeholder: replace each one with what is described below, keeping its position, its size and its direction. Add no object where the input image shows none. Do not add, move or remove openings, passages or blocks.
{VIEW}
The place is a cave cut by a stream into grey-brown bedrock, which broke into much older tunnels. The smooth mid-grey vault, walls and floor are natural water-worn rock: rounded scallops, ledges and ribs, damp and dark at the foot, pale mineral streaks where water runs down, short stalactites on the vault, no moss away from daylight. The floor is bare wet rock with gravel bars and grey silt along the water, a few loose stones. The dark grey rounded shapes are natural rock too: ribs and boulders of the same stone. The pale grey-blue flat blocks and slabs are ancient cut stone: large dressed slabs of a paler, finer, cooler grey stone, perfectly flat faces, sharp straight edges, tight joints, no ornament, stained by seeping water and dusted with silt, never eroded; where a block ends in the open its edge is broken off clean. The pale grey-blue tilted slabs and cylinders lying on the floor are fallen pieces of that same cut stone: floor slabs, a lintel, plain pillar drums, half sunk in silt and gravel, chipped at the corners. The black rectangles are dark openings. The flat blue is shallow clear water over gravel, almost still.
Underground, dim: cold grey daylight comes from the cave mouth far behind the viewer and falls in one soft shaft from the tall slot onto the cut stone; everything else sinks into shadow, the far corners almost black. Muted earthy palette: stone grays, cold grey-blues, earth browns, bone whites; no saturated colors, no glow.
No statues, no faces, no carved figures, no reliefs, no skulls, no bones, no coffins, no columns left standing, no arches, no bricks, no mortar joints, no torches, no fire, no lanterns, no crystals, no glowing fungus, no light from the stone or the water, no lava, no treasure, no chests, no fog, no light rays, no ropes, no planks, no timber, no spider webs, no egg sacs, no new creatures, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

---

## Views

### V1 — Chamber from the tunnel (the look-setting view)

Input: `refs/V1 chamber from the tunnel ref.png`. Save as `V1 chamber from the tunnel.png`.

```
View at eye level from the end of the stream tunnel, looking north-east across the chamber. On the left, the tall block of ancient cut stone stands out of the cave wall up to the vault: high in its face, the tall dark slot of a passage, with cold daylight inside it. Right of it and lower, a second block of the same stone with a dark doorway and, in front of the doorway, a short broken stub of floor hanging over the chamber. Under the stub, on the cave floor, the fallen pieces: tilted slabs, a lintel, two pillar drums lying and one stump standing. Behind them, three tall dark ribs of natural rock stand against the east wall. On the right, the shallow stream runs toward the viewer; it starts at a small round still pool on the cave floor, in front of the rock ribs, and there is no water beyond that pool. A low boulder lies at the foot of the left block. The two spiders stay where they are. The vault is natural rock with short stalactites.
```

### V1b — Chamber by torchlight

Input: `refs/V1 chamber from the tunnel ref.png` (the same capture). Save as `V1b chamber by torchlight.png`.

Replace the template's **fifth line** (`Underground, dim…`) with:

```
Underground, dark: one warm torch held by the viewer, out of frame at the lower left, lights the floor, the nearest boulder and the foot of the cut stone for a few metres and no further; a faint cold grey light inside the tall slot high on the left; everything else is black. Muted palette: soot blacks, warm stone browns near the viewer, cold grays beyond; no other light, no glow around objects.
```

and delete `no torches, no fire, ` from the last line. View paragraph: V1's.

### V2 — From the ledge to the door

Input: `refs/V2 from the ledge to the door ref.png`. Save as `V2 from the ledge to the door.png`.

```
View from the edge of the high slot, looking east and down along the cut face. On the left, close, the flat face of ancient cut stone runs away from the viewer. Ahead and a little lower, the broken stub of floor stands out of that face in front of a dark doorway: between the viewer and the stub is an open gap. Below, on the cave floor, the fallen slabs and pillar drums lie in silt, and the shallow stream runs from the round pool on the right. Behind the stub, three tall dark ribs of natural rock rise to the vault; a dark gap behind them is a low natural passage. The far wall is natural rock in shadow.
```

### V3 — Corridor into the room

Input: `refs/V3 corridor into the room ref.png`. Save as `V3 corridor into the room.png`.

Replace the template's **fifth line** with:

```
Underground interior, very dim: a little cold grey light comes from behind the viewer and from the opening on the right; the room ahead is nearly dark. Muted palette: cold grey-blues, stone grays; no saturated colors, no glow.
```

View paragraph:

```
Interior of an ancient passage of cut stone, 2.4 m wide, seen along its length: flat walls, flat floor and flat ceiling of large tight-jointed slabs, silt and a few fallen chips along the foot of the walls, thin white mineral streaks down one wall. On the right, the bright strip is the side passage that leads back to the doorway. Ahead the passage opens into a room: on its far wall the dark grey-green panel is the inscribed wall, and in front of it stands a plain low plinth of cut stone, with nothing on it.
```

### V4 — The room

Input: `refs/V4 the room ref.png`. Save as `V4 the room.png`.

Replace the template's **fifth line** with the same line as V3. View paragraph:

```
Interior of an ancient room of cut stone, 6 by 7 metres, seen from the corner by its doorway. Flat walls and ceiling of large tight-jointed slabs, a floor of the same slabs under a thin layer of silt. On the left wall the dark grey-green panel is the inscribed wall: rows of thin incised lines, worn. In the middle of the room, a plain square plinth of cut stone, waist high, with nothing on it. In the far corner the floor has given way: a dark ragged breach with one broken slab tilted down into it, natural rock showing at its edge, and darkness below. On the right, the edge of the doorway the viewer came through.
```

### V5 — The mouth from the stream

Input: `refs/V5 the mouth from the stream ref.png`. Save as `V5 the mouth from the stream.png`.

Replace the template's **fifth line** with:

```
Overcast sky, cold diffuse daylight, damp air. The cave opening is dark inside, with no light in it. Muted earthy palette: stone grays, mossy greens, earth browns; no saturated colors, no glow.
```

View paragraph:

```
View from the stream bank outside, looking east at the foot of a steep rock scarp. In the middle, the mouth of the cave: a low dark arch in the rock face with the shallow stream running out of it toward the lower left. The grey rounded shapes and the pale blocks stacked over the arch are large natural boulders of the scarp's own rock, wedged in a crack above the opening, with moss and ferns in their joints. The white and pale blue shapes inside the opening are the dark wet rock of the tunnel and the stream. The textured rocks at the right of the mouth stay. The scarp is rough weathered rock with moss, grass on its top and trees above. The grassy bank in the foreground stays as it is. The spider at the mouth stays where it is.
```

### V6 — Chimney exit

Input: `refs/V6 chimney exit ref.png`. Save as `V6 chimney exit.png`.

Replace the template's **fifth line** with the same line as V5, without its second sentence, and delete
`no ropes, no planks, no timber, ` from the last line. View paragraph:

```
View at eye level on the grassy top of the scarp, looking north-east. In the foreground, a slot cut into the ground: the long pale grey-blue blocks either side of it and behind it are ancient cut stone, their tops almost flush with the grass, turf creeping over their edges; between them a ramp goes down into the dark, with one old hemp rope tied off at its edge and rough timber steps laid on the ramp. Behind the slot rises a tall crag of weathered rock; the dark grey boxes on its side are rough natural ledges of that crag. The boulder on the right stays. Beyond, on the left, the wooded valley and the hills stay as they are.
```

### V7 — Cutaway from above

Input: `refs/V7 cutaway from above ref.png`. Save as `V7 cutaway from above.png`.

Replace the template's **fifth line** with:

```
A cutaway plan view: even, soft, cold light with no cast shadows, the solid rock round the cave shown as flat dark stone. Muted palette: stone grays, cold grey-blues; no saturated colors, no glow.
```

and delete `no planks, no timber, no spider webs, no egg sacs, ` from the last line. View paragraph:

```
Plan view straight down into the cave with its roof cut away; north is up. On the left, the stream tunnel comes in from the mouth and opens into the chamber. Across the chamber the shallow stream runs from the round spring pool at the lower right to the tunnel. At the top of the chamber, the pale grey-blue shapes are ancient cut stone: the two blocks of the cut face side by side, the slot passage running up from the left block to the ramp with timber steps at the top, and from the right block the passage that turns right into the square room at the upper right, with its plinth, the dark grey-green inscribed wall and the dark breach in its lower corner. In front of the right block, in the middle of the chamber, the fallen slabs and pillar drums lie in a heap, only there. At the right of the chamber, three round dark ribs of natural rock stand in a row; the narrow strip behind them is a low natural passage. At the bottom, the pocket is the alcove: the off-white sheets across it are old dusty spider webs and the three pale yellow balls are egg sacs of dirty grey-white silk, the size of a barrel, only there; the light orange-brown bars at the top are rough timber steps on the ramp. The grey rim all round is the cave wall cut through. The two spiders stay where they are.
```

---

## Build brief (facts the build keeps)

World coordinates (x east, z north), heights in world y. The massing outline is a first draft: the verdict may move it.

| Piece | Where | Size / levels |
|-------|-------|---------------|
| Mouth, tunnel | (120, −112) → (126, −112) → (131, −108.5) | Unchanged: floor 7.6 → 9, 4.4 m wide |
| Chamber outline (massing) | (130.6, −110.6) (132.5, −113.5) (133.5, −117.5) (134.5, −121) (138, −122) (140.5, −120.5) (140.5, −117) (144, −116.5) (148, −114.5) (150.3, −110) (150.8, −105) (152, −101) (150, −98.6) (146.5, −99.5) (144.5, −102.5) (141.5, −100.6) (131.5, −100.6) (130.4, −104.5) | Floor 9; vault 8.5 in the captures (target: 9 east of x 136, 7.5 west) |
| Spring pool, channel | Pool (145.5, −112), r 2.2; channel (145.5, −112) (140, −111) (135, −110) (131.7, −109.6), then as today | Depths as today |
| Cut block, slot (kept) | x 133.5–139.5, front z −103.5; slot x 135.3–137.7 | Slot floor 13, 5 m tall |
| Door block | x 139.5–144.3, front z −103.2 | Doorway x 140.7–143.1, floor 12, 3.2 m tall |
| Stub | x 140.7–143.1, z −105..−103.2 | Top 12; 3 m from the slot's east edge, 1 m lower |
| Corridor | From the door north to z −97.5, then east to x 147 | 2.4 m wide, 3.2 m tall, floor 12 |
| Room | x 147–153, z −102.5..−95.5 | Floor 12, ceiling 16.5; plinth (150, −98); inscribed wall on the east wall |
| Breach | x 148.6–151.2, z −102.5..−100 | Drops to the gallery floor 9 |
| Rock rib | (147, −104.6) → (147.6, −110), about 3 m thick | Floor to vault |
| Pool gallery | East of the rib, x 148.5–150.5, from under the breach south to the pool | About 2 m wide, 2.4 m headroom under the room's floor |
| Collapse field | x 138–145, z −109..−105 | Top under y 11 within 3 m of the cut face |
| Alcove | Round (137.5, −119.5), mouth at z −117 | Floor 9 |

Constraints:

- **Rock cover.** Ground over the cave is y 20 at x 124–132 and 24–28 east of x 136: the vault stays 2 m or more
  under it. Nothing grows west of x 130 or north of z −100.6 except the ancient passages.
- **Two levels in the north-east.** The gallery passes under the room: its roof stays at or under y 11.5 there. The
  shell script has one vault per point today; the build adds that.
- **One-way steps.** Neither the slot (13) nor the stub (12) may be reached from the chamber floor: rubble tops under
  y 11 within 3 m of the cut face (the best held jump reaches 10.4 from the floor). The jump from the slot's edge to
  the stub is sized with a measured jump before the model is final. Stub → floor is a 3 m drop.
- **Kept from the cave stream pass:** mouth, tunnel line and floors, slot, chimney line and exit (129, −88), the two
  terrain holes and their `NavMeshLink`s, the stream bed's walk into the mouth.
- **No new terrain hole.** The room, the corridor and the gallery are closed underground.
- **Enemies** (`Enemies/CaveSpiders`, `WildsMarkers/Marker_BroodMother`) are hand-owned: moving them is asked first.
  Proposed: one spider by the collapse field, one by the pool, the marker in the alcove.
- **Ownership.** `Cave` stays a Sites root; dressing is built as pieces under `Cave/Pieces`; pack pieces are
  placeholders and resolve only on a machine with `Assets/Hivemind`.
- **Ground.** No terrain inside: the floor is the shell (rock, gravel, silt as materials or pack ground pieces).
  `camp-ground.json` is not touched.
- **Light.** No light object but the look volume and what daylight needs to read on the cut face (to settle in
  Play); no `ClockNightLight` in the cave.
- **Budget.** 150,000 triangles at full detail, asked first above that. Pack rock walls are 6,000–12,000 each and
  ancient plates about 6,000 at full detail (five LODs).

---

## Verdict log

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|----------------------------------------|
| V1 | 2026-12-10 | to judge | Meshy `nano-banana-pro`, 9 credits, capture alone, fixed template. Carry: smooth pale dressed slabs with thin tight joints and sharp edges against scalloped grey-brown rock with pale mineral streaks; cold light in the slot; door, stub, fallen slabs and drums as massed; three dark ribs; stalactites in rows along the vault's ribs; wet rock floor with gravel and loose stones; no webs. Differs from: the pool is a dark patch of water at the ribs' foot, not round |
| V1 (first try) | 2026-12-10 | no | Meshy `nano-banana-pro`, 9 credits, capture alone. Carry: cut blocks as large pale dressed slabs with tight joints against scalloped grey-brown rock; cold light in the slot; door, stub and fallen pieces where the massing put them; ribs, stalactites, gravel and silt floor, shallow stream. Ignore: ropes and planks on the floor and the right wall, webs across the vault and walls, an egg sac on the left, a pale shape at the right edge (all made up: the template named them). Differs from: the round pool is gone, the stream runs on into the back |
| V1b | 2026-12-10 | to judge | Carry: warm light on the near floor and boulder, cold light in the slot. Ignore: the cut stone turned white-blue and the whole chamber is lit (a torch should reach a few metres) |
| V2 | 2026-12-10 | to judge | Carry: the gap and the stub read at once; the stub as one thick slab with a broken front edge; plain doorway with no frame; drums and slabs in silt under it; ribs as three tall boulders with a dark gap behind; mineral streaks on the far wall. Differs from: the slot's inside is blue-grey stone, not lit |
| V3 | 2026-12-10 | to judge | Carry: large slabs with thin joints on walls, floor and ceiling; white mineral streaks; chips along the wall feet; plain plinth; the inscribed wall as a darker panel of fine line rows |
| V4 | 2026-12-10 | to judge | Carry: damp stains down the walls and on the floor; the breach as a ragged hole with natural rock at its edge and one slab tipped in; plain cube plinth. Ignore: the inscription came out as rows of Latin-like letters (the ancients' writing is open: lines, not letters) |
| V5 | 2026-12-10 | to judge | Carry: four or five large boulders leaning into an arch round the opening, moss and ferns in their joints, the inside black, the stream running out over gravel. Ignore: water running down the arch's inside |
| V6 | 2026-12-10 | to judge | Carry: low kerbs of pale cut stone about 0.4 m out of the turf, grass at their feet; timber steps on the ramp; one rope on an iron ring at the top. Differs from: the Tooth painted as a blocky crag (the `tooth` site's business) |
| V7 | 2026-12-10 | layout only | Carry: where things lie (collapse heap in front of the door block, ribs on the east side, pool at the south-east, webs and sacs in the alcove only, gravel bars along the stream). Ignore: the outdoor stream painted as a second tunnel with timber steps, orange bars at the alcove's mouth, the room shrunk, the passages painted as solid slabs |

Generated by Claude through Meshy (`meshy_image_to_image`, `nano-banana-pro`, 16:9): V1 twice (first try not kept),
then the seven others together with the capture first and the accepted V1 second; 81 credits in all. For V3–V7 the
template's fourth line (materials) was cut down to what the view shows (interiors: cut stone and the inscribed wall
only; V5: natural rock and water only; V6: cut stone kerbs and the crag only), and its second line no longer names
spiders or trees where there are none.

### Answers to the eight questions (2026-12-10, from the artworks)

1. **Ancient stone:** smooth, pale, cool grey dressed slabs 1–2.5 m long with thin tight joints and sharp edges,
   water-stained, no pattern and no ornament; the natural rock is browner, scalloped, with pale mineral streaks.
2. **Collapse field:** as massed: four slabs, a lintel, three drums and a stump in one heap under the stub, nowhere else.
3. **Webs:** none in the chamber (the webbed first try read as noise); the alcove only, with a few strands at its mouth.
4. **Door and stub:** a plain rectangular opening with no frame; the stub one thick slab with a broken front edge.
5. **Room:** damp-stained slabs, a plain cube plinth, the breach a ragged hole with natural rock at its edge and one
   slab tipped in. The inscribed wall is a darker panel of fine incised line rows, never letters.
6. **Light:** a cold fill inside the slot and a soft wash on the cut face; the door reads by value alone (pale
   stone, black opening) and needs no light of its own.
7. **Mouth:** four or five large boulders leaning into an arch round the opening, moss and ferns in the joints, the
   inside black.
8. **Chimney exit:** low kerbs about 0.4 m out of the turf, timber steps, a rope on an iron ring.

**Decided by the user on 2026-12-10:** the eight answers above are accepted. The ancient stone (cut face, stub,
corridor, room, plinth, kerbs, fallen slabs and drums) is modelled in the Blender script as plain bevelled slabs:
the CaveOfHiddenTomb plates, pillars, walls and arches are dark, mossy, carved or brick-built and do not match the
artworks. The pack is kept for natural rock only (boulders, rock walls, stalactites). Pipeline: generated prefab as
the Sites tool's `Cave` root, built as pieces under `Cave/Pieces`.

## As built (2026-12-10)

Built captures: `Art/Artworks/Starting area/Cave/built/` (`<view> built.png` with temporary lights for the shapes,
`built 12h` / `built 23h` taken in Play; V7 is a cutaway from above, V8 the pool gallery, V9 the alcove).
How it is built and moved: `Editor/World/CLAUDE.md` → Wilds → *Cave pieces*.

- **32 pieces** under `Area1_Blockout/Cave/Pieces`: `Shell` (rock, floor, `Water`), `CutFace_Slot`, `CutFace_Door`
  (with the stub), `Corridor`, `Room` (inscribed wall, plinth, breach), `Fallen_Slab_1..4`, `Fallen_Lintel`,
  `Fallen_Drum_1..3`, `Fallen_Stump`, `Rib_1..3`, `Boulder_1..3`, `Mouth_L / R / Top / Crown / Cap / L2 / R2`,
  `Stalactites`, `Webs`, `EggSac_1..3`. 136,274 triangles at full detail (budget 150,000); the script's own meshes
  are 32,392 of them, the pack rocks the rest.
- **Differs from the artworks:** the cut stone is flat slabs with recessed joints and a generated stain texture, with
  no chips at the wall feet and no damp runs; the breach is a square hole with one tipped slab, not a ragged one; drums
  are 28-sided; the mouth takes seven boulders stacked up the face, not an arch of five, because the terrain hole is
  taller than the passage; no moss or ferns; egg sacs are plain balls and the webs faint; the chimney exit keeps the
  tool's kerbs, rope and timber steps (no iron ring).
- **Light:** one cold point light in the slot (in the parts file, moves with `CutFace_Slot`); it does not follow the
  clock, so the slot still glows at night. `Environment/LookVolumes/Cave` (hand-owned, `Data/Look/Look_Cave`: exposure
  −0.3, cold filter, less saturation) covers the chamber, room and tunnel. In Play the chamber is dim at noon and
  black at 23:00 away from the slot; the room and the alcove are dark at all hours.
- **Walk (edit-mode harness):** mouth → chamber → pool gallery and alcove with no jump; ledge → stub by the jump
  (3.5 m, 1 m down) → corridor → room; breach → gallery; held jump from the floor, the rubble, the lip and the boulder
  tops out at 10.44 (stub 12, ledge 13). No Play walk was done.
- **Enemies (moved on the user's word, hand-owned):** spiders at (138.3, −107.2) by the collapse field and
  (143.6, −113.4) by the pool; the brood mother marker in the alcove at (137.5, −117.5).
- **Hand moves by the user (2026-12-10):** `Cave/Chimney` and `Cave/Chimney_Sill` nudged out of the terrain. They are
  kept only once saved in the Hand Edits window: a Sites run before that puts them back.
