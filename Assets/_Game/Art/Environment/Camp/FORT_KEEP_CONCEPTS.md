# Fort keep and underkeep: reference captures, artwork prompts and build brief

> Read this before generating artwork for the fort's keep, its underkeep or the portal in the west bank, or before
> building them. It follows `Art/ART_DIRECTION.md`, `CLAUDE.md` in this folder and `FORT_WALLS_CONCEPTS.md` (the
> fort's stone, already built). Spec: `_bmad-output/implementation-artifacts/spec-area-1-fort-keep-interior.md`.

Before this pass the keep was a solid 6 × 6 m block with shut boards for doors, and the bank under it was bare
terrain with cobble paint stretched up the slope. Nothing lay under the fort.

---

## The place

The Company did not choose this hill for its view. It found a podium of huge cut blocks there, older than anyone's
memory, and set its tower on it because that saved digging foundations. Only later did the masons break through the
floor and find that the podium was hollow.

- **The keep** is the Company's: rough grey masonry, plank floors on heavy joists, ladders instead of stairs because
  they were quick and cheap. A store, a guardroom that opens on the wall-walks, a sleeping room behind arrow loops,
  a watch room with one barred window per side, and an open roof with the best view of the camp.
- **The undercroft** is where the two builds meet: the old blocks for walls, the Company's plank ceiling over them.
  It is almost empty. Men don't like to sleep there.
- **The dungeon** is the old stone alone: a corridor, one plain room with a bench, chains and a barred opening onto a
  dark space that nobody has cleared. The Company added iron and a lantern, nothing else.
- **The portal** is the old way in, cut in the west bank and facing the garrison: a tall round archway of the same
  blocks. The Company hung an iron gate in it and keeps it raised, because one of its guards stands there day and night
  (user, 2026-12-22).
- **The bank** is a rock face, the same rock as the cliff at the fort's side entrance (user, 2026-12-22): the podium and
  the archway stand out of it.
- Everything inside, from the portal to the roof, is the Company's ground at all hours.
- **At night** one lantern burns beside the portal, the watch room's lantern shows through its windows and the arrow loop below them is lit.

Who cut the old stone stays open (`../ANCIENT_CIVILIZATION.md`): the artworks must not answer it.

## What the artworks should settle

1. **The portal's stone**: how large the blocks read next to a man, how thick the arch's ring of wedge stones is, how
   it differs from the plain wall round it.
2. **The portal and the bank**: how the stone comes out of the slope (a clean block, or half buried and broken at the
   edges), how much of the bank is bare rock and how much grass and scrub stays on its ledges.
3. **The iron gate**: how thick its bars are, how its spikes end, how much of it hangs below the arch when raised, how
   it is held up (a slot in the stone, chains).
4. **The keep's foot**: how the podium meets the masonry above it, and how tall it reads from the road.
5. **Windows and loops**: size, depth of the splay, bars.
6. **The floors**: boards and joists, the hatch's edge (bare, or a frame), how the ladder is fixed at the top.
7. **The dungeon's ceiling**: flat slabs as captured, or something else that the old builders would have done.
8. **The dungeon's dressing**: how little is enough (bench, chains, bucket, bars) before it looks unfinished.
9. **Light inside**: how dark the rooms can be with one lantern and still be read.
10. **Ground at the portal**: how trodden, how wet at the sill, how far the grass comes back.

---

## How to generate

1. Input image: the view's capture in `Artworks/Starting area/Fort keep/refs/` (1920 × 1080). Image-to-image,
   composition kept, 16:9. Route: Tripo Studio (Claude in Chrome), Nano Banana Pro, once the user agrees the views and
   the cost.
2. Prompt: the **template** below with the view's paragraph in place of the `{VIEW}` line.
3. Save beside the `refs` folder under the name given (`Artworks/Starting area/Fort keep/`).
4. Generate **D1 first** and judge it: it sets the look. Then give the accepted D1 as a second reference image to every
   later view, open the template's second line with `Repaint the first input image.` and append to it:
   `The second image is a material and construction reference only: copy its stone, wood, iron and details, never its camera, its layout or its objects.`
   Name D1's own mistakes after that sentence: `In the second image only, do not copy: …`.
5. **D4, D5 and D6 are interiors and D7 is the night view**: each replaces the template's light line, as given under
   the view. The three interiors also leave out the *Ground materials* line and the
   last sentence of the paragraph above it (the bank's rock face): neither is in them.
6. Fill the verdict log.

Finished objects in the captures: the fort's stone walls (dark cut blocks below, grey masonry above), the log palisade
and its open gate, the treadwheel crane and the rocks, the camp's timber buildings, the garrison. The steep bank's shape is
real, but its **stretched cobble pattern is not**: the build clads it in kit rocks, and the prompts paint it as a rock face. Every smooth single-coloured shape is a
placeholder:

| Placeholder | Stands for |
|-------------|-----------|
| Mid-grey | The Company's masonry: the keep above its podium, parapet, merlons, inside walls (D4) |
| Dark blue | The old cut blocks: podium, portal, corridor, dungeon and undercroft, their floors and ceilings |
| Bright orange | Carpentry: the keep's doors, gallery, joists, upper ladders, benches, table, stool, bucket |
| Mid-brown | Plank floors |
| Near-black | Iron: the raised gate, window bars, the dungeon's bars, chains, the two lower ladders |
| Pale yellow cylinder | A cask |
| Dark brown box | A chest |
| Off-white sheet | Papers on the table |
| Bright yellow boxes | Iron lanterns |
| Black panel | The dark space behind the bars |

---

## Template (same for all seven views)

Keep every line **verbatim**; only `{VIEW}` changes (and the lines named in step 5).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Repaint the input image. Keep the camera, the composition and the position, size and proportions of every structure exactly as they are. Keep the shapes of the terrain, the rocks and the trees, and repaint their surfaces; ignore the hard cast shadows of the input. The textured stone walls, the walls of upright sharpened logs, the timber buildings and the timber crane are finished: keep them exactly as they are. Every smooth single-coloured box, slab, pole and cylinder is a placeholder: replace each one with the object described below, keeping its position, its size and its direction. No flat dark blue, bright orange, bright yellow or flat grey surface may remain anywhere, including in the foreground and at the edges of the image: every one becomes real weathered stone, wood or iron. Do not add, move or remove walls, towers, doors, windows or buildings, and add no object where the input shows none.
{VIEW}
The place is the stone keep of a trading company's labour camp, built on the cut-stone podium of a much older vanished people. The flat dark blue shapes are that old stone: huge close-fitted blocks of dark blue-grey stone, each as tall as a man, with knife-thin joints and flat plain faces, their edges chipped, damp stains running down them, lichen and moss in the joints; it is plainly older than everything standing on it. The flat mid-grey shapes are the company's masonry: thick walls of rough-cut grey local stone in uneven courses with wide washed-out mortar joints and larger squared blocks at the corners, rain streaked. The bright orange shapes are heavy plain carpentry in weathered wood and pitch-stained dark oak, pegged and bound with iron. The near-black shapes are blackened iron with a little rust. Every other placeholder is named in the view description above. The steep bank under the podium and round the archway is the hill's own rock: large brown-grey rock blocks split along beds and joints, stacked as they weathered, with grey and pale green lichen, dark damp seeps, grass and weeds on the ledges and a little ivy; wherever the input shows a smooth steep slope or a stretched pattern of cobbles, paint this rock face, keeping the slope's outline.
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Litter lying flat on the ground: pale wood chips and curls of bark near cut wood, scattered straw, grey ash and charcoal round a fire, small stones, a few twigs. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
Overcast sky, cold diffuse daylight, damp air, damp ground. Muted earthy palette: stone grays, lichen greens, weathered wood browns, earth browns, olive and straw grass; no saturated colors, no glow.
No round towers, no pointed roofs, no spires, no gothic windows, no pointed arches, no closed gate, no wooden door in the archway, no glass, no statues, no carved figures, no faces, no skulls, no bones, no blood, no runes, no lettering, no heraldry, no banners, no plaster, no brick, no polished stone, no light coming from the stone, no cobblestones, no paving, no laid gravel paths, no flowers, no lush green, no snow, no lit lanterns, no smoke, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

---

## Views

Camera poses are for the built captures (position → look-at point, field of view).

### D1 — The portal from the garrison road (the look-setting view)

Input: `refs/D1 portal from the garrison road ref.png`. Save as `D1 portal from the garrison road.png`.
Camera (−11.9, 1.8, −37.1) → (−5, 3, −40.1), 68°.

```
Eye-level view across a trodden road at an old open archway in the foot of a steep bank. In the middle a massive block of the old dark cut stone, more than three times a man's height, stands out of the slope, with a plain projecting slab along its top and a lower stepped block of the same stone behind it, against the fort's wall. In it a tall plain round archway, wide enough for two men side by side: two thick jambs and a ring of huge wedge-shaped stones, no carving. The archway is open. A heavy iron gate of thick square bars is raised up into the stone, and only its lower edge hangs under the crown of the arch: a few cross bars and a row of blunt iron spikes, high above a man's head. Under it an empty passage of the same stone goes straight into the dark. A small unlit iron lantern hangs on the wall left of the archway. One broad worn slab of the old stone is the threshold, a low step above the ground. On the far left stands the corner of the keep's podium, the same old blocks rising out of the image. On both sides of the archway the bank is a rugged rock face of large brown-grey rock blocks split along beds and joints, stacked as they weathered, tight against the cut stone, with grass on its ledges and a few fallen stones at its foot; no cobbles and no laid stones on it. Above it runs the fort's finished stone wall. On the right a finished gate of sharpened logs stands open on a cart ramp. Ground: a darker trodden line of packed earth and boot prints crosses the grass from the road to the threshold, with a bare stamped patch beside the left jamb where a guard stands all day, and a small wet patch in front of the threshold; coarse grass everywhere else along the bank's foot; the road in the foreground is packed brown earth and small stones.
```

### D2 — The keep from the fort road

Input: `refs/D2 keep from the fort road ref.png`. Save as `D2 keep from the fort road.png`.
Camera (−10.2, 1.8, −9.6) → (−1.6, 12, −31), 66°.

```
Eye-level view from the road looking up at the fort's keep, a tall square tower that dominates the image. Its lower half is the podium of old dark cut blocks, a sheer smooth-faced mass rising straight out of the grassy bank, with a clean edge at its corner and dark damp streaks. Its upper half is the company's rough grey masonry with larger blocks at the corners, a thin projecting course under a parapet of plain square merlons. High on each visible side is one small deep window with iron bars, and below it narrow arrow loops, one above the other. At the podium's right foot, further down the road, the dark block of an old stone archway stands out of the bank, stepped against the wall behind it, with an unlit lantern on it. On the left the finished crane, tower, bridge and boulders on their rocky hill. On the right the finished tall plank wall of a timber building, close to the viewer. The bank under the keep is a rugged rock face of large brown-grey rock blocks split along beds and joints, stacked as they weathered, like the finished rocky hill on the left, with coarse grass on its ledges; no cobbles and no laid stones on it. Ground: the road is packed brown earth with small stones, damp, with shallow ruts and boot prints; coarse grass along the bank's foot.
```

### D3 — Overview from the south-west

Input: `refs/D3 overview ref.png`. Save as `D3 overview.png`.
Camera (−31, 36, −58) → (−1, 11, −36), 54°.

```
High view from the air over the camp and its fort. In the middle the fort's square keep: a tall base of the old dark cut blocks, rough grey masonry above, one small barred window high on each visible side with arrow loops below, plain square merlons round an open flat roof of planks with a hatch and a bench. A narrow timber gallery on beams runs round the keep's inner corner and joins the two wall-walks. From the keep the finished stone walls run away along the edge of a grassy bailey. At the foot of the bank, below the wall and to the right of the keep, the dark stepped block of an old stone gateway faces the camp: a round archway standing open on a dark passage, the spikes of a raised iron gate just showing under its crown, and an unlit lantern beside it. The bank round it and under the keep is a rugged brown-grey rock face with grass on its ledges, no cobbles on it. The finished shingled buildings, log walls and tower of the garrison stand in the lower left, the rest of the camp behind it, a river and bare trees beyond. Ground: packed brown earth roads; one thin trodden line leaves the road and ends at the old archway.
```

### D4 — The watch room

Input: `refs/D4 watch room ref.png`. Save as `D4 watch room.png`.
Camera (3.2, 23.2, −33.5) → (−0.7, 22.4, −28.6), 76°.

Replace the template's light line (`Overcast sky…`) with:
`Interior, dim: cold grey daylight comes through three small barred windows and the open hatch in the ceiling, the corners stay in shadow. Muted earthy palette: stone grays, dark wood browns; no saturated colors, no glow.`

```
Eye-level view inside the keep's top room, a plain square guard's lookout. The walls are the company's rough grey masonry, bare, sooty near the ceiling. Three small deep windows, their sides splayed through a thick wall, each closed by two crossed iron bars, with a pale valley seen through them. The floor is wide worn planks, grey and dusty, with a square open hatch in the near foreground framed by a plain timber edge. The ceiling is thick dark joists carrying boards. In the far corner a plain fixed wooden ladder of two stout rails and round rungs, pegged to the joists, climbs through a square hatch to the roof. Against the left wall a rough table with papers under a stone and a small unlit iron lantern, a round stool beside it; against the far wall a plain bench; on the right a dark iron-bound chest.
```

### D5 — The dungeon room

Input: `refs/D5 dungeon room ref.png`. Save as `D5 dungeon room.png`.
Camera (1.6, 2.0, −43.1) → (6.2, 1.6, −37.6), 78°.

Replace the template's light line with:
`Underground interior, dark: the only light is one iron lantern with a small warm flame on the far wall and a weaker one out of sight in the corridor, falling off quickly into deep shadow; no daylight. Muted palette: cold blue-grey stone, black iron, one small warm light; no saturated colors, no light coming from the stone.` Take `no lit lanterns, ` out of the negative line.

```
Eye-level view inside a bare square chamber under a fort, built entirely of the old dark cut stone: huge close-fitted blocks for walls, very large flat slabs for the floor, flat slabs across the ceiling, damp and stained, with a little moss at the foot of the walls. It is far older than its few furnishings and nearly empty. On the left edge a deep plain opening leads to the entrance passage. In the left wall a tall plain doorway opens on a short corridor with the foot of a blackened iron ladder at its end. Between that doorway and the corner a rough plank bench stands against the wall, with two short iron chains and shackles hanging above it. In the right wall a wide opening is closed by a heavy grid of rusted iron bars, and behind the bars there is only darkness. Beside it hangs one small lit iron lantern. Further right an old wooden bucket stands against the wall. Floor: bare slabs, dusty, damp in the joints, with a darker trodden path between the openings.
```

### D6 — The undercroft and its ladder

Input: `refs/D6 undercroft and ladder ref.png`. Save as `D6 undercroft and ladder.png`.
Camera (3.4, 7.0, −28.4) → (−1.2, 7.0, −32.6), 80°.

Replace the template's light line with:
`Underground interior, dark: the only light is one iron lantern with a small warm flame on the right-hand wall, and a faint grey light falling through the open hatch in the ceiling; the corners stay in deep shadow. Muted palette: cold blue-grey stone, dark wood, black iron, one small warm light; no saturated colors, no light coming from the stone.` Take `no lit lanterns, ` out of the negative line.

```
Eye-level view inside an almost empty square cellar where two ages of building meet. The walls and the floor are the old dark cut stone: huge close-fitted blocks and large flat slabs, damp and stained. The ceiling is the company's: heavy rough-hewn dark joists carrying boards, laid across the top of the old walls. In the far corner a fixed ladder of blackened iron, two straight rails and thin round rungs, bolted to the stone, climbs to a square open hatch in the boards. One small lit iron lantern hangs on the wall to the right of the ladder. In the right foreground stands one old cask with rusted hoops. At the bottom edge of the image is the corner of a square opening in the floor slabs. Nothing else is in the room.
```

### D7 — The portal at night

Input: `refs/D7 portal at night ref.png`. Save as `D7 portal at night.png`.
Camera (−12.3, 1.8, −43.8) → (−5, 3, −39.6), 64°.

Replace the template's light line with:
`Night, overcast and moonless, very dark: a faint cold blue ambient light just separates the shapes, and the only warm light is the one lantern beside the archway, lighting the stone round it, the raised gate's spikes and a small patch of ground, falling off quickly. Muted palette: near-black blues, cold stone grays, one small warm light; no saturated colors, no light coming from the stone.` Take `no lit lanterns, ` out of the negative line.

```
Eye-level night view of an old open archway in the foot of a steep bank, seen a little from the right. A massive block of the old dark cut stone stands out of the slope, a plain projecting slab along its top, a lower stepped block of the same stone behind it. In it a tall plain round archway with thick jambs and a ring of huge wedge-shaped stones, open on a black passage. A heavy iron gate of thick bars is raised into the stone; only its lower cross bars and its row of blunt spikes hang under the crown of the arch. One small iron lantern with a low warm flame hangs on the wall left of the archway. One broad worn slab is the threshold. Behind it on the left the sheer podium of the keep, the same old blocks, rises into the dark. On the right the bank is a rugged rock face of large split blocks with grass on its ledges, its edges just caught by the lantern, no cobbles and no laid stones on it. On the far left the unlit finished buildings of the camp and bare trees below a dark hill. Ground: a trodden line of packed earth and boot prints leads to the threshold, with a small wet patch in front of it that dully catches the lantern; coarse grass along the bank's foot; packed earth road in the foreground.
```

---

## Build brief (facts the build keeps)

World coordinates (x, y, z), metres.

| Element | Position and size |
|---------|-------------------|
| Keep | Centre (0.8, −31), 8 × 8 outside (x −3.2..4.8, z −35..−27), walls 1 m, inside x −2.2..3.8, z −34..−28. Podium ± 4.25 up to y 11.5. Top y 26.6, unchanged |
| Floors | Roof 24.8, watch room 21.4, upper room 17.95, guardroom 14.5, store 10, undercroft 5.2, dungeon 0.3 |
| Watch windows | 0.9 × 1.3, y 22.3–23.6, one centred on each side, crossed bars |
| Arrow loops | y 18.9–20.0 on four sides; one more on the west side at y 15.6–16.6 |
| Keep's doors | Guardroom level (y 14.5–16.65): south x −0.83..0.22, east z −32.1..−31.05 |
| Portal block | x −3.2..−1.7 (built 2.2 m further out, moved back on 2026-12-22 at the user's request; the captures and artworks show the old place), z −43..−37, top y 5.9 and a coping to 6.2; the second step behind it (x −2.45..−1.4, up to y 8.7) was removed on 2026-12-23, rocks cover the block's top instead |
| Archway | z −41.3..−38.7 (2.6 m), springs at y 2.6, crown y 3.9; a ring of seven wedge stones 0.7 m thick, 0.2 m proud |
| Iron gate, raised | 2.6 m wide at x −2.68, spikes at y 2.75 (2.45 m over the threshold), its top hidden in a slot up to about y 5.5 |
| Threshold | x −3.85..−1.7, z −42.05..−37.95, top y 0.3 |
| Lantern | (−3.45, 2.5, −37.6), on the wall north of the archway |
| Guard's place | Beside the north jamb, about (−4.6, −38.1), clear of the opening and of the worn line |
| Passage | Archway's section to x −1.7, then x −1.7..1.2, z −40.9..−39.1, ceiling y 2.7 |
| Dungeon room | x 1.2..8.2, z −43.5..−36.5, ceiling y 3.9. Barred opening in the east wall, z −41..−39 (a gate since 2026-12-30: `FORT_DUNGEON_CONCEPTS.md`) |
| Corridor | x 2.0..3.4, z −36.5..−34, through the keep's south foundation |
| Hatches | 1.0 wide × 1.15 deep, a landing strip of about 1.2 m behind each |

| Ladder (x, z) | Climber faces | From → to | Skin |
|---------------|---------------|-----------|------|
| 2.6, −29.2 | north | 0.3 → 5.2 | Iron |
| −1.1, −32.8 | south | 5.2 → 10 | Iron |
| 2.6, −29.2 | north | 10 → 14.5 | HutWood |
| −1.1, −29.2 | north | 14.5 → 17.95 | HutWood |
| 2.6, −32.8 | south | 17.95 → 21.4 | HutWood |
| −1.1, −29.2 | north | 21.4 → 24.8 | HutWood |

**Constraints**

- **The gate never moves in this pass**: it is raised, with no lever and no way to close it. It is a real grille, built
  so that a later pass can lower it. Nothing solid hangs below y 2.7.
- **A Company guard stands at the archway at every hour**: two nameless men in shifts, after the camp guards
  (`Data/NPCs/CampGuard/`, `Scripts/AI/NPC/CLAUDE.md` → *Work gangs*), with a bed in the garrison and a torch at night.
- The portal's front stands at x −3.2 (captures: −5.4); the bank's foot is levelled where it would cut across the
  threshold. The fort gate's lane (x −7.4) stays clear.
- The west wall's old base ends at y 3.0 over the passage: the passage's ceiling stays under it. The west and north
  walls' ends stop at the keep's outside face, or they show inside the undercroft (seen in the first captures).
- Terrain holes only inside the keep and at the portal's passage. Behind the archway (x −2.9..−1.95) the ground rises
  from y 2.5 to 8 within one terrain cell: the portal block, a dark sheet behind the rocks and the rocks themselves cover that hole.
- A bake sees the terrain without its holes: the corners that touch only hole cells are sunk.
- The two wall-walks, the corner gallery and the hoarding keep working; the wall-walk circuit stays whole.
- The keep stays the only tall shape: nothing is added above y 26.6.
- The keep and the underkeep are fixed. Tables, benches, chests, casks, the bucket and the lanterns are pieces.
- Restricted at all hours: keep inside, roof, underkeep. Not the wall-walks, not the bailey.
- 35,000 triangles for the keep and the underkeep together; the rock face has its own 40,000.

**Rock face (as the fort side entrance's cliff)**

- Kit slabs `TheMessengerMountain/SM_Rock_07/08/09` (about 1,200 triangles each, their own collider), laid flat against the
  steep faces by the rock plan of `Prefabs/World/FortSideEntrance/CLAUDE.md` (`cliff_cladding.py`), from a fresh ground
  capture. Kit material unchanged, so both cliffs are one stone.
- **Extent:** the west bank from the keep's north-west foot (z ≈ −26) to the log fence by the fort gate (z ≈ −50), x −6..−0.5.
- **Pieces:** groups the user can move (three planned, four built), each rock on its own under its group: north of the podium, between the podium and
  the archway, south of the archway.
- **Clear of:** the archway, its threshold and the guard's place; the road (nothing past x −6); the fort gate's leaf. The
  wall's old cut base stays in view above the rocks.
- Rocks are Not Walkable. No rock may make a climb onto the bailey: checked in the play test.

**Ground brief**

- **Zone:** a new one at the portal, x −9..−1, z −46..−34. No zone covers it today; it stops short of `fort-gate`
  (z −47) and of the garrison's zones (x −10).
- **Bank:** the stretched `TL_Camp_Cobble` becomes rocky cliff under and between the rocks, grass on the ledges.
- **Worn line:** 1.5 m wide (built 3 m wide, and approved so), threshold (−3.9, −40) → (−6.2, −39.8) → (−7.9, −39.2) → (−10, −37.2), on to the garrison's main gate.
- **Guard's patch:** bare earth round (−4.7, −38.3), radius about 1.4.
- **Wet spot:** none built (the decals are at their cap); bare earth in front of the threshold, (−4.9, −40.4), radius 1.5. **Stony spot:** the bank's foot, (−5.4, −44).
- **Grass:** along the bank's foot and against the portal's sides, none on the worn line.
- **Clutter:** none planned. The caps add up to 1,196 of the 1,200 pieces allowed; a few loose stones at the bank's foot
  would need another recipe's cap lowered.
- **Decals (planned, not built: cap reached):** boot prints along the worn line, one puddle at the wet spot. No ruts: no cart comes here.

---

## Verdict log

**Decided by the user on 2026-12-22:** the rows, the ten answers and the build plan below are agreed as proposed ("Start the build"),
the rocks south of the log fence included.

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|----------------------------------------|
| D1 portal from the garrison road | 2026-12-22 | yes, second try | **Carry:** plain round arch of seven huge wedge stones on tall single-stone jambs, blocks about a metre high, a projecting slab on top, the gate as flat square bars with spear-shaped points and brown rust, a passage that turns black at once, an iron lantern on the wall, puddles before the threshold, tufts of grass at the jambs. **Ignore:** the podium at the left edge in small masonry (it is the old blocks, D2); the half-painted bank. |
| D2 keep from the fort road | 2026-12-22 | yes | **Carry:** the podium in huge old blocks with a clear line where the small rough masonry starts, large squared stones at the keep's corners, one deep barred window with a stone sill per side, thin loops, big weathered rocks with grassy ledges against the podium's foot. **Ignore:** the small masonry on the podium's west side; the south-west loops stay as in the capture. |
| D3 overview | 2026-12-22 | yes, for materials and rocks | **Carry:** where the rock face runs, including the stretch south of the log fence up to the gatehouse; plank roof with hatch and bench. **Ignore:** the missing battlements on the keep, the podium cut down to one course. |
| D4 watch room | 2026-12-22 | yes | **Carry:** rough small masonry, sooty near the ceiling, wide grey planks, dark joists and boards, light timber frame round the hatch, ladder pegged to a joist, table, stool, bench and iron-bound chest. **Ignore:** the extra window over the chest (one per side). |
| D5 dungeon room | 2026-12-22 | yes | **Carry:** huge blocks and floor slabs, a ceiling of very large flat slabs, rusted bars on a black opening, two chains over a plank bench, almost nothing else, dirt trodden into the slabs between the openings. **Ignore:** the lantern on the floor (it hangs on the wall, out of the way). |
| D6 undercroft and ladder | 2026-12-22 | yes | **Carry:** old blocks under the Company's joists and boards, iron ladder, one lantern, one cask, damp and moss low on the walls. **Ignore:** the sky in the hatch (it opens into the store). |
| D7 portal at night | 2026-12-22 | yes | **Carry:** one lantern lighting the left jamb and a patch of ground, the rest dark; ledged rock with grass right of the archway; the podium's blocks behind it. **Ignore:** the straw. |

**Generated on 2026-12-22** by Claude through Tripo Studio's web page, driven in Chrome, at the user's request. Nano Banana Pro,
16:9, 1376 × 768, 0 credits (free quota, 67 → 75 of 100). Eight images: D1 twice (`… v1.png` is the first try), the others
once. D1 v1 followed the template and lost the camera: a wall with a gate onto open ground, and the crane the template
names. All later images opened the second line with *"Edit the (first) input image: keep exactly the same framing, camera
height, perspective and outlines, so that the result could be laid over the input and every edge would match"*, named only the
finished objects that view shows, and called the old stone "dark grey with only a faint cold tint" and the rock "large
irregular natural rock masses, never squared, never laid in courses". The composition held in all of them. D4 took D2 as its
second image (the Company's masonry), the others D1.

### Answers to the ten questions

1. **Portal's stone:** blocks about 1 m high, jambs of two tall stones, seven wedge stones, no carving.
2. **Portal and bank:** a clean block with rocks set tight against both sides; grass and a little ivy on their ledges. The
   second step behind it becomes a **rough patch of the Company's masonry** on the wall (D1, D7), not more old stone.
3. **Gate:** flat square bars with spear points, about 1 m showing, sliding in a slot; no chains in sight.
4. **Keep's foot:** podium blocks of 1–1.3 m up to y 11.5, a small offset, then the Company's small masonry.
5. **Windows:** as captured, with a stone sill and crossed bars.
6. **Floors:** wide planks on joists; a timber frame round each hatch, flush with the boards so that nobody trips on it.
7. **Dungeon's ceiling:** very large flat slabs.
8. **Dungeon's dressing:** as painted, nothing more.
9. **Light inside:** one warm lantern per dark room, corners left dark but readable.
10. **Ground:** trodden earth with puddles before the threshold, tufts at the jambs and along the rocks.

### Build plan

- **Keep and underkeep:** generated prefab in the fort's own tool root (`build_fort_walls.py` → `FortWallsBuilder` → Sites),
  as the fort is today. A place command `Place Area 1 Fort Keep` adds what the prefab can't hold: terrain holes, doors,
  restricted area, look volume, the two guards' places and beds.
- **Fixed parts:** `Keep` (shell, floors, hatches, ladders, gallery) and `Underkeep` (portal, gate, passage, room, corridor).
- **Pieces the user can move:** watch table with its lantern and stool, watch bench, watch chest, guardroom table, arms rack,
  bedding, upper room chests, store casks, undercroft cask, undercroft lantern, dungeon bench, dungeon lantern, bucket, portal
  lantern, roof bench.
- **Rock face:** a hand-owned root of its own, as at the side entrance, so that no tool run replaces a moved rock. Four groups:
  north of the podium, between podium and archway, south of the archway, and south of the log fence up to the gatehouse (D3).
- **Guards:** two nameless men, 06–18 and 18–06, each in a garrison bed another guard leaves free at those hours.
- **Ground:** as in the ground brief; no clutter added (both zones carry `"clutter": false`), no decals.

## As built

Built and approved by the user on 2026-12-22 / 23 (`spec-area-1-fort-keep-interior`). Contract, tools and limits:
`Prefabs/World/FortWalls/CLAUDE.md`. Captures: `Artworks/Starting area/Fort keep/built/` (D1–D3, D7, D8 and D12 show the
archway at its final place; D9 corridor, D10 roof and D11 guardroom are extra views).

- **Archway moved back.** At the second pause the user found it stuck out of the cliff: its front went from x −5.4 to
  −3.2, in line with the keep's podium. The size table above has the final numbers; the artworks show the old place.
- **No masonry behind the archway.** It was built (x −2.45..−1.4, leaning on the wall) and removed on 2026-12-23: the user did not want
  cut stone above the archway, and wanted the entrance to merge into the cliff. Rocks lie over the block's top and round both
  its sides instead; the slab on top no longer projects, and a dark sheet behind the rocks closes the terrain hole. D14–D16 show it;
  D1–D3, D7, D8 and D12 still show the masonry.
- **Old stone:** a texture of its own (`T_Fort_Worn`, `M_Fort_AncientWorn`), not the cave's cut stone: blocks about a
  metre high on the podium, the archway and the underkeep.
- **Lanterns:** four burn at all hours (guardroom, store, undercroft, dungeon room), not one per dark room at night.
- **Left out:** dirt trodden into the dungeon's floor, ivy, and on the ground the puddle and boot prints (decal cap).
- **Rock face:** 36 kit rocks, 39,812 triangles, in the four groups planned and `Rocks_Arch` over the archway. The two highest rocks between podium and
  archway were dropped: the wall stands in front of the bank there and they hung on bare stone.
- **Guards** share two beds with other guards (`GuardBed_NorthPost`, `GuardBed_QuarryRoad`), not one.
- **Rocks north of the podium** stand further round the corner than the brief's extent: x 5.0..7.8, z ≈ −24, on the bank below
  the side entrance's bench (two of its wood chips had to go).
- **Night light:** the watch room's windows are open and barred, so no glow pane: its lantern lights them, and the glow pane is in the
  upper room's north arrow loop.
- **Triangles:** keep, underkeep and furniture 22,122 of 35,000; the whole fort 58,068.
- **Ground levelled** by hand edits (captured sculpt) in and beside the doorway: eleven corners, the bank's foot would have
  crossed the south jamb.
