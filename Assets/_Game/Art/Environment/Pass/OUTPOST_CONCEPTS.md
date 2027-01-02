# OUTPOST_CONCEPTS.md — the Company's post on the mountain pass

> Read when generating or judging an outpost artwork (T1–T8), or before building the pass's gates, barracks, office or training ground.
> Spec: `spec-area-1-pass-outpost`. Rules it follows: `Art/ART_DIRECTION.md`, `../Camp/CLAUDE.md`, `.claude/rules/tripo-studio.md`.
> It stands round the night camp, which keeps its shape: `NIGHT_CAMP_CONCEPTS.md`. Its old masonry matches `RUINS_CONCEPTS.md`.
> Status: **artworks made 2027-01-02** (Claude in Tripo Studio, 9 images, 180 credits). Verdicts, answers and build plan accepted by the user the same day. Nothing built yet.

Before: the convoy's camp lay open on both sides. The only gate stood at the far end of the stone bridge, and the road behind the player had none.

## The place

The ancients kept a station here: two walls across their road, a hall cut into the rock, a house by the bridge. The Company pulled most of it
down for the stones of its bridge, then put guards in what was left. Since the war closed the pass, they check who comes through.

Two hands, always told apart:
- **Old work:** big fitted grey blocks, worn edges, open joints, mouldings only. Nobody has repaired it in stone.
- **Company work:** rough camp wood set on top, in front or in the gaps. It was made by guards with an axe, not by the camp's carpenters.

| # | What | Size and place (world x, z) |
|---|------|------|
| 1 | **West gate** | An old wall from the cliff to the drop, (-725.8, 173.5) to (-720.4, 153.4), opening 3.6 m at (-724, 166.9). Shut for good |
| 2 | **Barracks** | Old hall in the rock behind the awnings. Front at z 196.2, 13 m wide, 5.5–6.5 m high; room about 10 × 8.6 m, 4.8 m high, floor 61.6; door at x -669 |
| 3 | **Office** | Old house half in the rock, 9.4 × 7 m, front middle (-622.3, 156.9), turned 37° to face the road, floor 59. Plank roof. Off limits |
| 4 | **Bridge gate** | Old wall at the bridge's near end, (-601, 137) to (-614.6, 132.2), opening 3.6 m at (-607.7, 134.7). Shut until the roll call |
| 5 | **Training ground** | x -689 to -678, z 175 to 184: old paving cleared of turf, three practice posts, a weapon rack |
| 6 | **Robbed walls** | Knee-high, along the drop: (-677, 163) to (-671, 161), (-664, 160.6) to (-657, 161), (-654, 161.6) to (-646, 162.4); three standing stubs |
| 7 | **Old paving to the rock arch** | Sunken slabs, (-703.5, 168) (-704.6, 165) (-707.4, 161) (-709, 156) (-709, 143) |
| 8 | **Broken old path** | On the first step above the barracks, (-689, 194.5) to (-669, 202.5), reached by the hidden scramble. One small find |

Six beds in the barracks: the five guards, and the convoy guard who marches down in the morning.

## What the artworks should settle

1. **Gates:** how much of the old wall still stands, and how broken its top is.
2. **Wood on stone:** how the Company's planks and posts sit on the old blocks (in front, in the gaps, on top).
3. **Barracks' front:** how much of it shows over the awnings, and how it grows out of the rock.
4. **Office:** how ruined it may be and still be a room somebody works in.
5. **Old paving to the arch:** how easy it is to notice from the road.
6. **Training ground:** how much paving is clear, how much is still turf.
7. **Night:** which lights are enough to read both gates and the barracks' door. The way to the arch stays dark.

## How to generate

Tripo Studio, Nano Banana, 16:9, one image per view. 20 credits an image on 2027-01-01: read the page's price first, and ask.
**T1 first**, from its capture and, as second image, `Artworks/Starting area/Pass ruins/U1 face.png` (the masonry). Stop for the verdict.
Then T4, T5, T6, T7 and T8: their capture first, the accepted T1 second. **T2 and T3 from their capture alone:** they show T1's place from
another distance, and the model mixed the two pictures there before (`RUINS_CONCEPTS.md`, lessons).

Captures: `Art/Artworks/Starting area/Mountain pass/Outpost/refs/<ID> <name> ref.png`, taken in Play at 13:00 (T7 at 23:00). Results beside `refs/` as
`<ID> <name>.png` (real PNGs). The plan drawn on the map: `Outpost/outpost plan.jpg`.

| Placeholder in the captures | Stands for |
|-----------------------------|------------|
| Grey-green boxes | Ancient masonry: walls, pillars, paving slabs, fallen blocks |
| Dark red-brown boxes | The Company's planks: gate leaves, wall patches, doors |
| Light orange-brown | The Company's posts, beams, furniture, practice posts |
| Grey-brown sheets | Plank roofs |
| Near-black rectangles | Dark window and door openings |
| Dark blue-black bars and boxes | Spears and swords; an iron-bound chest; an iron fire basket |
| Dark brown boxes | Crates, chests, ledgers and packets on shelves |
| Off-white flat boxes, balls | Straw mattresses and an open book; sacks |
| Pale yellow cylinder | A barrel |
| Small yellow box | A lantern |

Errors of the captures, not of the plan: T7 has a weak added moon so that the shapes read; in T6 the rock outside the broken wall is missing.

## Template (keep verbatim, only `{VIEW}` and `{LIGHT}` change)

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Edit the first input image: keep exactly the same framing, camera height, perspective and composition, and the place and size of every building, wall, opening, road, rock, tree and mountain. Keep everything that is already finished in it. The smooth single-coloured shapes are rough placeholders: replace every one of them with the real thing described below. No flat single-coloured surface and no plain box may remain. Add no building and no object where the first image shows none.
The second image is a material reference only: copy its stone, moss, wood and colours, never its camera or layout.
{VIEW}
The grey-green shapes are very old stonework: great fitted blocks of the same grey stone as the mountain, each as long as a man's arm or longer, worn rounded edges, open joints, a few blocks pushed out of line or missing, plain stepped mouldings, no mortar, dark moss, pale lichen and black water streaks. The tops of the walls are ragged where stones were taken away. Where a wall meets the cliff it runs into the rock without a straight seam.
The brown and orange shapes are far newer and much poorer work, made by guards with an axe: rough split planks and round logs of grey-brown weathered wood, uneven ends, gaps between the boards, iron nails and rope, set in front of the old stone or wedged into its gaps. Anybody can see at once which part is old stone and which part is later wood.
Ground materials. Trampled earth is dark brown packed soil with a fine crust, small embedded stones and boot prints, darker and damp where it is walked most. Mud is wet dark grey-brown, churned, with shallow puddles that dully reflect the sky and the walls, never mirror-bright. Grass is short coarse meadow grass in muted olive and straw colours, uneven, in tufts and clumps where it meets bare ground, with a few weeds, nettles and dock leaves at wall feet; never lawn, never bright green. Litter lying flat on the ground: pale wood chips and curls of bark near cut wood, scattered straw, grey ash and charcoal round a fire, small stones, a few twigs. Where ground meets a wall, a post or a rock, it is darker, wetter and grassier, and mud is splashed a little way up the bottom boards and logs.
{LIGHT}
Muted earthy palette: stone grays, weathered wood, mud browns, straw and rust-coloured late autumn plants; no saturated colors.
No cobblestones, no flower beds, no snow on the ground, no lush green, no towers, no flags, no banners, no carved faces, no statues, no writing, no tree roots on the walls, no fog, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

`{LIGHT}` by day: `Overcast late autumn sky, cold diffuse daylight, soft even light without hard sun shadows, damp air.`
Without a second image (T2, T3), leave the line that starts with "The second image" out. T1 uses `U1 face.png`: its roots and trees are not to be copied, the negative line says so.

## Views

### T1 — The hollow from the road (look-setting view)

Input: `refs/T1 hollow from the road ref.png`, then `Pass ruins/U1 face.png`. Save as `T1 hollow from the road.png`.

```
View at eye height from a mountain road, looking over a rounded hollow in the rock where a small guard post has been set up in the remains of an ancient road station. In the middle distance, against the cliff, stands the front of an old stone hall cut into the mountain: a low wide wall with flat pilasters, a stepped cornice broken in the middle, three small dark square windows high up and one dark doorway. The rock closes over its roof and both its ends. In front of it hang the two patched canvas awnings of a camp. In the left foreground, a small training ground: old square stone slabs, sunken and uneven, scraped clear of turf in the middle and still half covered by earth and dry grass at the edges, with three hacked wooden practice posts with a crossbar and a wooden rack with a few spears. Behind it a campfire with log seats and a covered wagon. Far right, beside the road, a small house of old stone half built into the cliff, patched with planks under a low plank roof, and knee-high remains of a wall along the drop. A wide worn road of packed earth runs past it all; narrow trodden paths lead from it to the doorway and to the training ground. Grass stands only at the feet of the walls and along the drop.
```

The first pass kept the front as a neat box of small green bricks and invented a long wall at the right. The accepted image is a second pass, made from the first one alone:

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Edit the input image and change only the three things named here; keep the framing, the camera, the light, the mountains, the trees, the road, the camp, the awnings, the wagon, the campfire, the posts, the stone slabs, the far house and the ground exactly as they are. First: the old stone hall behind the awnings. It is not built of small bricks: its front is made of huge fitted blocks of the same pale grey stone as the cliff behind it, each block as high as a man's chest and longer than it is high, only six or seven courses from the ground to the top, worn rounded edges, open joints, plain flat pilasters. Its colour is the grey of the cliff, with a little dark moss only in the joints and black water streaks under the top edge. Its top edge is ragged and broken: the stepped cornice survives over the left half only, on the right half two or three courses are missing where the stones were taken away. The cliff has closed over the building: grey layered rock lies on its roof, hangs over its top edge and covers both its ends with an irregular outline, so that the hall looks carved into the mountain and not placed in front of it. The three small dark square windows and the dark doorway stay where they are. Second: remove the long stone wall in the right foreground beside the road completely; in its place only dry grass, heather, rust-coloured ferns and a few low single stones half sunk in the earth, along the edge of the drop. Third: no other wall is added anywhere. Muted earthy palette, overcast cold diffuse daylight. No people, no animals, no text, no watermark, no frame. Wide 16:9 composition.
```

### T2 — From the ruins across the gorge

Input: `refs/T2 from the ruins ref.png`, alone. Save as `T2 from the ruins.png`.

```
View across a deep gorge at a huge layered cliff. Small in the distance, on a ledge in the middle of the cliff, lies a guard post: the low front of an old stone hall set into the rock, with a stepped top edge, three small dark windows and a dark doorway, and the thin line of two canvas awnings in front of it. Beside it three thin wooden posts. Along the ledge's edge run short knee-high remains of an old wall. At the left edge of the picture stands the end of a taller old wall with a wooden gate. Left of the middle a row of old sunken stone slabs crosses a slope of rust-coloured plants. The post is small, low and grey: it disappears in the mountain until the eye finds the straight lines. Above it dark firs and rust-orange larches.
```

### T3 — From above

Input: `refs/T3 from above ref.png`, alone. Save as `T3 from above.png`.

```
View steeply down from high above a mountain road that runs along a cliff. At the left an old stone wall with a wooden gate crosses the road from the cliff to the edge of the drop. In the middle a rounded hollow with a campfire, a wagon and a small stream; at its back the front of an old stone hall set into the rock with two canvas awnings; at its left a square of old stone slabs, half covered by earth; along the drop, short knee-high remains of a wall. At the right, beside the road, a small old stone house with a plank roof. At the lower right a second old wall with a wooden gate stands where the road reaches a stone bridge. From the road near the left gate a broken row of old sunken slabs leads down between boulders. The road is a worn band of pale packed earth, darker where people walk from it to the doorway, to the fire and to the house.
```

### T4 — The bridge gate and the office

Input: `refs/T4 bridge gate and office ref.png`, then the accepted T1. Save as `T4 bridge gate and office.png`.

```
View at eye height along a mountain road. Close at the left stands a small house of old stone, half built into the cliff: thick walls of great blocks up to the height of a man, above them and in the gaps a patchwork of rough planks, beam ends, a low plank roof weighed down with a few stones, a small window with a wooden shutter propped open above it, and a heavy plank door standing open into the dark. A lantern hangs beside the door. At the end of the road an old stone wall closes the way from the cliff to the edge of the drop: two thick square gate pillars with plain capstones, and between them a shut gate of two heavy plank leaves with a wooden bar across it. Beside the gate a small lean-to roof on two posts for the man on watch. At the right the road's edge with dry grass, heather and ferns, and a large boulder. The road is packed earth, stony and worn in front of the gate; a trodden patch of darker earth lies in front of the door; grass and nettles stand at the foot of the house.
```

### T5 — Inside the barracks

Input: `refs/T5 barracks inside ref.png`, then the accepted T1. Save as `T5 barracks inside.png`. Light line: interior, below.

```
View at eye height inside an old stone hall cut into a mountain, now a small guards' barracks. Two thick square stone pillars with plain stepped capitals carry a ceiling of huge stone slabs. Walls of great fitted blocks; in one place at the back the bare rock of the mountain shows. At the left three double bunks of rough logs and planks with straw mattresses and grey wool blankets, one of them untidy. At the back wall three plain wooden chests and a wooden rack with spears. At the right a raised hearth of rough stones with a low fire and a hood of stones above it, black with soot. In front a long plank table with two benches, and on it a few wooden bowls and a jug. A lantern hangs on the left pillar. The floor is old stone slabs under trodden dirt and straw, darker on the way from the door to the table.
```

Light: `No daylight except a little cold grey light from the doorway behind the viewer. Warm dim light from the hearth and one lantern, soft shadows, dark corners that stay readable.`

### T6 — Inside the office

Input: `refs/T6 office inside ref.png`, then the accepted T1. Save as `T6 office inside.png`. Light line: interior, below.

```
View at eye height inside a small ruined stone house that serves as an office. The walls are great old blocks. The left wall is broken: its top is missing and at its far end it has fallen so low that a man could climb in, with fallen blocks inside on the floor and grey rock and sky behind it. Above, a low roof of rough planks on round beams, with a gap of daylight at the left. In the middle a plain plank desk with an open account book, an inkwell and a small lantern, and a simple chair behind it. At the back wall a tall plank shelf with a few small boxes, bundles and ledgers. At the right a small iron-bound chest. In the corner at the left, taken goods: two crates, three sacks and a barrel. The floor is old stone slabs with trodden dirt, wet and dark under the gap in the roof, with a few dead leaves below the broken wall.
```

Light: `Cold grey daylight falls through the broken wall and the gap in the roof. One small warm lantern on the desk. Soft shadows, dark corners that stay readable.`

### T7 — Night

Input: `refs/T7 night ref.png`, then the accepted T1. Save as `T7 night.png`. Light line: night, below.

```
View at eye height at night over a camp in a hollow of the mountain. In the middle a campfire under a tripod with a pot, log seats and a stack of firewood. Behind it, against the cliff, the low front of an old stone hall with a broken stepped cornice, three dark windows and one doorway with warm light inside, and two patched canvas awnings on poles in front of it. At the left of the fire the dark shapes of three practice posts on old stone slabs. Far left, where the road leaves the hollow, an old stone wall with a shut plank gate, lit by one lantern. At the right edge a lantern on a post.
```

Light: `Clear cold night, weak blue-grey moonlight. Warm light only from the campfire, the doorway, the lantern on the post and the one lantern at the far gate; each lights only a few metres round it. Everything between them is dark, but the shapes stay readable, as in a game at night.`

### T8 — The west gate

Input: `refs/T8 west gate ref.png`, then the accepted T1. Save as `T8 west gate.png`.

```
View at eye height from a narrow mountain road between a big boulder and the cliff, looking at a gate that closes the road. An ancient stone wall runs from the cliff at the right, where it steps up and disappears in the rock, to the edge of the drop at the left. Its top is broken, and the lowest part is raised with a fence of rough upright planks. In the middle two thick square gate pillars with plain worn capstones; between them two heavy plank leaves, shut, with cross boards, and a thick log laid across them in iron brackets. The gate has not been opened for a long time: dead grass and blown earth lie against its foot. A lantern hangs on the left pillar. At the right, against the cliff, a small plank lean-to on two posts with a bench for the man on watch. Snowy mountains behind. The road is packed earth and small stones, with dry grass at the foot of the cliff.
```

## Build brief (facts the build keeps)

**Sizes:** the table of *The place*. Doorways at least 1.8 × 2.4 m, gate openings 3.6 × 3.75 m. At most 75,000 new triangles seen from close.

**Stays as it is:** fire, log seats, wagon, ox, stream, both awnings and the bedrolls, lookout, hidden scramble, the road's line, the rock arch, the stone bridge.
The view from the camp to the ruins across the gorge stays open: nothing above knee height between x -680 and -645 along the drop, and Theo's place (-667.5, 164) stays free.

**Gates:**
- The wall of each gate reaches the brink itself, and its end leaves no foothold round it. West: the ground falls gently there (62 at the road, 56 at z 154, 51 at z 150), so
  the wall runs far down. Bridge: a lower shelf (y 54–57) lies west of the gate, at x -630 to -618, z 132 to 150. Both are proven in Play with the player's own jump and slide.
- Leaves as `SwingGate` leaves, outside the bake. The old gate at the bridge's far end goes, its guard too.

**Ground to cut and clear:**
- *Barracks:* a terrain hole in the cliff's face. The rock over the room is 7 to 11 m thick from z 200 on, but only 2 to 10 m at z 198: the first two metres need rock laid
  over the front. Of `PassDressing/NightCamp/Rock_Step1_Back`, the slabs 00, 02, 04, 05, 06, 07, 10, 11, 12, 13, 15 and 16 stand in or before the room and are relaid (`pass-camp-rocks.json`).
  One tie of each awning falls inside the front and moves.
- *Office:* the ground rises from 59 at the road to 62–65 in the middle of the plot and 68–78 behind it: a cut of 2 to 3 m. Seven crag pieces stand on the plot
  (`MountainCrags`, found 2027-01-02): add the plot, both gate lines and the barracks' roof to `keep` of the `crags` block, then `pass_crags.py` and `Place Area 1 Crags`.
- Plants on the plots go through the pass ground's own run.

**People:**
- The player starts inside the west gate, at about (-717, 168).
- Five guards: by day gates, yard and office; from 22:00 two at the gates with torches, three asleep. `ConvoyGuard_2` is one of them. `ConvoyGuard_1` sleeps here and marches down.
- Viktor's fist fight takes place on the training ground. The barracks' door sees Lorenz's box on the wagon, 20 m away: taking it is harder before the guards sleep.
- Hartmann says "I have two guards, one for each gate": his lines change.

**Lights** (`ClockNightLight`): one lantern at each gate, one in the office window, the hearth and one lantern in the barracks. None on the way to the arch.

**Ground brief** (data in `pass.json` and `Area1PassTerrain`; the camp's ground tools do not reach the pass):

| What | Where |
|------|-------|
| Worn earth, 1.5–2 m wide | Road to the barracks' door between the awnings, (-669, 176) to (-669, 195); road to the training ground, (-684, 172) to (-684, 176); road to the office's door, (-627, 153) to (-623.3, 156) |
| Stones and gravel | The last 4 m before each gate, both sides |
| Mud | Round the ford and the pool's outlet, as today; the foot of the office's wall under the roof's edge |
| Old slabs (model pieces, not paint) | Training ground, way to the arch, broken old path |
| Grass | Wall feet, the training ground's edges, along the drop. None on worn earth |
| Litter | Ash and charcoal at the hearth's door, straw by the barracks' door, chips round the practice posts, small stones at the robbed walls |

## Verdict log

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|---------------------------------------|
| T1 (first pass) | 2027-01-02 | No (Claude) | Carry: the ground, the paving, the camp. Wrong: small green bricks, unbroken roofline, an invented wall at the right |
| T1 | 2027-01-02 | Accepted | Carry: chest-high grey blocks in six or seven courses, flat pilasters, the gap in the cornice right of the middle, rock lying over the roof and both ends, sunken slabs with heather between them, ruts and puddles in the road. Ignore: a fourth window |
| T2 | 2027-01-02 | Accepted | Carry: from the ruins the post is small and grey, found by its straight lines; the gate's end at the left. Ignore: small blocks, the long wall at the right, two black openings under the awnings |
| T3 | 2027-01-02 | Accepted, for the layout only | Carry: the stones of the bridge and the bridge gate as one kind of work, the office's plank roof, the worn road. Ignore: two small tents for the awnings, a cart without its cover, the slabs' pale green |
| T4 | 2027-01-02 | Accepted | The best view for wood on stone. Carry: stone up to a man's height, planks and beams above it, roof held down with stones, propped shutter, lantern beside the door, lean-to beside the gate |
| T5 | 2027-01-02 | Accepted | Carry: pillars of four or five big blocks, one piece of bare rock in the back wall, log bunks tied with rope, chests in a row, trodden dirt from the door to the table. Ignore: pewter mugs (wood or clay here) |
| T6 | 2027-01-02 | Accepted | Carry: the broken wall stepped down to knee height with its blocks inside, light through the roof, goods in the left corner, ledger and lantern, iron-bound chest. Ignore: three round stones in the corner |
| T7 | 2027-01-02 | Accepted | Carry: one lantern at the gate and the lit doorway are enough to find both; cornice left standing at both ends. Ignore: the blue of the rock (it comes from the capture's added moon) |
| T8 | 2027-01-02 | Accepted | Carry: pillars with worn caps, log across the leaves, plank fence in the wall's gaps, dead twigs against the gate. Ignore: the wall's second stretch behind the boulder |

T2 and T3, from their capture alone, kept camera and layout. The downloads are JPEG files now, 1344 x 756.

## Answers (accepted by the user, 2027-01-02)

1. **Gates:** pillars and cliff end whole, about 5 m. The wall between them and the drop is broken to different heights, planks fill the low parts.
   The boulder inside the west gate (`Rock_West_1`) comes close to the wall: the wall stays at least 3 m above its top there, or the boulder is moved.
2. **Wood on stone:** three ways only: planks standing on a broken wall, planks in a gap, a lean-to against a wall.
3. **Barracks' front:** all of it above the awnings shows, 6 to 7 courses. Rock lies over the roof and both ends. The cornice stands at both ends, with a gap right of the middle.
4. **Office:** three walls whole, the fourth broken down to knee height at the back. The plank roof has one hole above it.
5. **Paving to the arch:** single sunken slabs with gaps, flush with the earth. The first ones are seen from the road, the rest only from the path.
6. **Training ground:** clear in the middle, slabs lost under turf on the cliff's side.
7. **Night:** the lights of the build brief are enough. No light is added.

## Build plan (accepted by the user, 2027-01-02)

**Pipeline:** a generated prefab with a place command, as the pass ruins: `models/pass outpost/Source~/build_pass_outpost.py` (Blender) -> FBX and parts file ->
`PassOutpostBuilder` -> `Tools/World/Place Pass Outpost`. Masonry helpers come from the ruins' script, wood from the camp's.

**Pieces, each movable by hand:** west gate; west wall to the cliff; west wall to the drop; west lean-to; barracks' front; barracks' room with pillars and hearth; each
double bunk; table with benches; spear rack; chests; office with its roof; desk and chair; shelf; taken goods; office chest; bridge gate; bridge wall to the cliff; bridge
wall to the drop; bridge lean-to; training paving; each practice post; yard rack; three robbed walls; three standing stubs; paving to the arch; broken old path.

**Order:** model, ground (`pass.json`, holes, crags, rock slabs), place command, gates and player start, guards and Hartmann's lines, rebake, captures by day and at 23:00, then a pause.
