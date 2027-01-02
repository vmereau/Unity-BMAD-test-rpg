# Pass Ruins Concepts — reference captures, prompts and build brief

> Read when generating or judging a pass ruins artwork (U1–U7), or before changing the ruins in the cliff west of Area 1.
> Art rules: `Art/ART_DIRECTION.md`; the way in (arch, ledge, jumps): `ROCK_BRIDGE_CONCEPTS.md`; image route:
> `.claude/rules/tripo-studio.md`. Spec: `spec-area-1-pass-ruins`. Status: **built 2027-01-02** (*As built*, at the end; pipeline: `Prefabs/World/PassRuins/CLAUDE.md`).
> This is a **look test for this site only** (2027-01-01): the ancients' look stays open in `Environment/ANCIENT_CIVILIZATION.md`.

## Decided by the user

- Reference: the temples of Angkor (Ta Prohm) for how roots and masonry hold each other, not for their decoration.
- Tree: giant old beeches, smooth pale grey bark, thick flowing roots, almost bare in late autumn.
- Carving: mouldings only (stepped cornices, door frames, pilasters, worn abstract bands). No bodies, no faces.
- Inside: plain walkable rooms and corridors in the mountain, real sizes, no story content. Their design comes later.
- **The ruin is part of the cliff face** (2027-01-01, drawn on the massing): the rock closes forward to a line from
  about (-687, 69.5) to (-655, 75.5). The yard goes; a terrace 6-7 m wide where the ledge lands narrows to almost nothing at
  the east end. The old gate no longer stands alone: it becomes the doorway in the face.

## What the build keeps

- The arch and the broken ledge stay the only way in and out. Jump gaps (4.1, 2.4, 2.4 m) and deadly falls unchanged.
- Nothing past the gaps offers a foothold; no invisible walls. The corridor's window over the gorge is no second way in.
- The cliff fills the trench behind the ledge (up to 18 m deep today), so that ledge, ruin and window read as one face.
- The chest, the two goblins and their saved ids stay; their spots must be found again on the terrace or inside.

## Placeholders in the captures

| Placeholder | Stands for |
|-------------|------------|
| Grey-green smooth shapes | Ancient masonry, cornices, door frame, fallen blocks |
| Pale beige smooth shapes | Beech trunks and roots; with the real grey beech on top they are **one** tree |
| Near-black rectangles | Dark openings |
| Rough textured rock | The cliff; its shapes near the ruin are a sketch |

## Template (keep verbatim, only `{VIEW}` changes)

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded.
Edit the input image: keep the same framing, camera height, perspective and composition, and the place and size of the cliff, the openings, the trees and the rock ledge. The smooth single-coloured shapes are rough placeholders: replace every one of them with the real thing described below. No flat single-coloured surface, no tube and no plain box may remain in the result.
{VIEW}
The grey-green shapes are one very old stone building, carved out of the cliff and built on with great fitted blocks of the same grey stone: worn rounded edges, open joints, blocks pushed out of line, stepped cornices in three or four courses, a heavy moulded door frame, flat pilasters, one worn band of plain geometric pattern under the cornice. The loose boxes on the terrace are fallen broken blocks, chipped and half sunk in the earth. Where rock meets masonry the rock has flowed over the stone like a slow wave, with a ragged edge, cracks running from one into the other, and the same moss, pale lichen and black water streaks over both, so that nobody can tell where the building stops and the mountain begins.
The beige shapes together with the grey trees standing on them are giant ancient beech trees, one single trunk each, smooth pale silver-grey bark, a few last rust-coloured leaves. Their huge roots pour over the stone like melted wax: flattened against the wall, splitting, crossing and fusing into a net, as thick as a man where they start and thin as fingers where they end, gripping blocks and prying joints apart, framing the doorway and the windows. Every root grows out of a tree, and its end disappears into a crack, under a stone or into the earth: no root ends in a cut, no root hangs free as a straight pole.
The cliff is one continuous mountain face of grey stone in thick uneven beds, with cracks, damp seeps, moss and lichen in the shade. It runs without a seam from the ruin into the rock ledge.
Ground materials: trampled dark earth, fallen beech leaves, moss, small fallen stones, a little straw-coloured grass and rust-coloured fern, all lying flat and growing thicker at the foot of the wall.
Overcast late autumn sky, cold diffuse daylight, soft even light without hard sun shadows, damp air. Muted earthy palette: stone grays, silver bark, mossy greens, earth browns, rust leaves; no saturated colors.
No statues, no carved faces, no carved figures, no writing, no jungle plants, no palms, no hanging vines, no lush bright green, no towers, no stairs, no bridges, no railings, no wooden beams, no light coming from inside, no fire, no smoke, no light rays, no animals, no people, no text, no watermark, no logo, no signature, no frame. Wide 16:9 composition.
```

## Views

### U1 — The ruin in the cliff face (look-setting view)

Input: `Artworks/Starting area/Pass ruins/refs/U1 face ref.png`. Save as `U1 face.png` beside `refs`.

```
View across a deep gorge, looking straight at a sheer cliff face that has swallowed an ancient temple. In the middle a ruined stone front with one dark doorway and small square windows still shows in the rock, under the roots of a giant beech that stands on top of it. To the left the cliff has closed over the rest of the building: only two ragged holes in the living rock still show a piece of old wall with a dark window in it, one of them gripped by the roots of a smaller beech. At the right a third beech leans out of the cliff, its roots spread over the rock above a broken rock ledge that grows out of the same cliff and joins the narrow terrace in front of the doorway. Above, mossy slopes of bare rock and a dark fir forest.
```

The accepted version also asked for the overgrown upper slope. Full prompt, with the capture first and the third pass second:

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Edit the first input image: keep the same framing, camera height, perspective and composition, and the place and size of the cliff, the openings, the trees and the rock ledge. The second image is the accepted look of the same place: copy from it the masonry, the roots, the bark, the rock, the light and the colours exactly, but not its bare slope above the ruin. The smooth single-coloured shapes of the first image are rough placeholders: replace every one of them with the real thing described below; no flat single-coloured surface, no tube and no plain box may remain. View across a deep gorge, looking straight at a sheer cliff face that has swallowed an ancient temple. In the middle a ruined stone front with one dark doorway and small square windows still shows in the rock, under the roots of a giant beech that stands on top of it. To the left the cliff has closed over the rest of the building: only two ragged holes in the living rock still show a piece of old wall with a dark window in it, one of them gripped by the roots of a smaller beech. At the right a third beech leans out of the cliff, its roots spread over the rock above a broken rock ledge. The whole slope above the ruin, from the roots of the trees up to the forest, must be rich and overgrown, no longer bare rock: dark firs and rust-orange larches come down in groups from the forest to the edge of the cliff, with young beeches, saplings and dead leaning trunks between them, all rooted in cracks; low dark juniper and bilberry shrubs, rust-coloured ferns, dry heather and straw grass fill the hollows; thick cushions of dark green moss lie over the rock steps; fallen mossy trunks, boulders and drifts of rust-coloured beech leaves lie between; roots cross the ground and hang a little over the top of the cliff. Half buried in this growth stand the last stones of the temple's upper storey: two leaning broken square pillars, a piece of low wall and a few fallen cornice blocks, sunk, mossy and barely noticed. Bare rock still shows through in places. The grey-green shapes are the masonry: great fitted blocks of the same grey stone as the cliff, rounded worn edges, open joints, a broken cornice in stepped courses, a heavy stepped door frame, flat pilasters; the loose boxes on the terrace are broken irregular blocks of different sizes, chipped, mossy, half sunk in the earth. Where rock meets masonry the rock has flowed over the stone with a ragged edge, with the same moss, lichen and black water streaks over both. The beige shapes together with the grey trees standing on them are giant ancient beech trees, each one single trunk with the same smooth pale silver-grey bark from root to branch, without any break or change of colour. Their roots pour over the stone like melted wax, forking, crossing and fusing into an irregular dense net, and end by thinning out into cracks; no sawn ends. The cliff below the terrace is one continuous natural face of grey rock, with a few small ferns and tufts of grass in its cracks. Overcast late autumn sky, cold diffuse daylight, soft even light without hard sun shadows, damp air. Muted earthy palette: stone grays, silver bark, mossy greens, earth browns, rust leaves; no saturated colors. No statues, no carved faces, no carved figures, no writing, no jungle plants, no hanging vines, no lush bright green, no towers, no stairs, no bridges, no railings, no wooden beams, no light coming from inside, no fire, no smoke, no animals, no people, no text, no watermark, no logo, no frame. Wide 16:9 composition.
```

U2 to U7 were written whole, not with the template: each names only what its own view shows.

### U2 — From the camp

Input: `refs/U2 camp ref.png`, then the accepted `U1 face.png`. Save as `U2 camp.png`.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Edit the first input image: keep exactly its framing, camera height, perspective and composition, and the place and size of the cliffs, the openings, the trees, the rock ledge and the big mossy boulders in the foreground. The second image shows the same place painted from closer and is a material reference only: copy its masonry, roots, bark, rock, overgrown slope, light and colours, never its camera or layout. The smooth single-coloured shapes of the first image are rough placeholders: replace every one of them; no flat single-coloured surface, no smooth tube and no plain box may remain. View from a mountain camp, standing behind mossy boulders on the near side of a deep gorge, looking across at the far cliff. Small in the distance, an ancient temple has been swallowed by that cliff: a low stone front with a dark doorway under the roots of a giant pale beech, the one thing that catches the eye; to its left two ragged holes in the living rock with a piece of old wall and a dark window in each, one gripped by the roots of a smaller beech; to its right a third beech with its roots spread over the rock. Further right, in the tall bare cliff, one more ragged hole in the rock shows a bit of the same old wall and a small dark window: it has no roof, no straight top edge, it is a broken opening in the natural rock. Below the terrace stand natural rock pillars with flat tops and dark gaps between them, and to their right a broken natural rock ledge. All the rock is one continuous mountain face, the same grey stone, in big thick uneven beds with deep cracks, damp streaks, moss and lichen, varied in size, never a repeating pattern, without any straight edge or vertical seam. The slope above the temple is rich and overgrown: firs and rust-orange larches, saplings, dark low shrubs, rust-coloured ferns, moss cushions, fallen trunks and boulders, with leaning broken pillars and a piece of low wall half buried among them. Behind, a dark forest and high mountain rock with snow. Overcast late autumn sky, cold diffuse daylight, soft even light without hard sun shadows, a little mist deep in the gorge. Muted earthy palette: stone grays, silver bark, mossy greens, earth browns, rust leaves; no saturated colors. No statues, no carved faces, no writing, no jungle plants, no hanging vines, no lush bright green, no towers, no stairs, no built bridges, no railings, no wooden beams, no tents, no light coming from inside, no waterfall, no fire, no smoke, no animals, no people, no text, no watermark, no logo, no frame. Wide 16:9 composition.
```

### U3 — From over the gorge

Input: `refs/U3 gorge ref.png`, then the accepted `U1 face.png`. Save as `U3 gorge.png`. **For a retry give the capture alone** (see the lessons).

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Edit the first input image: keep exactly its framing, camera height, perspective and composition, and the place and size of the cliffs, the openings, the trees and the rock ledge. The second image shows the same place painted from closer and is a material reference only: copy its masonry, roots, bark, rock, overgrown slope, light and colours, never its camera or layout. The smooth single-coloured shapes of the first image are rough placeholders: replace every one of them; no flat single-coloured surface, no smooth tube and no plain box may remain. View from the air over a deep mountain gorge, looking at the far cliff that has swallowed an ancient temple. In the middle distance, on a narrow terrace, the small temple front with its dark doorway under the roots of a giant pale beech; to its left two ragged holes in the living rock with a piece of old wall and a dark window in each, one gripped by the roots of a smaller beech; to its right a third beech leaning over the rock with its roots spread over the cliff. At the right, in the tall bare cliff, one more ragged hole in the rock shows a bit of the same old wall with a small dark window, half filled with fallen rock. Below the terrace a line of natural rock: standing stones with flat tops and narrow gaps between them, then a broken rock ledge that runs to the right and becomes a natural rock arch leaving the picture at the lower right. The gaps stay open. All the rock is one continuous mountain face, the same grey stone everywhere, in big thick uneven beds with deep cracks, damp streaks, moss and lichen, varied in size, never a repeating pattern, without any straight edge or vertical seam; the smooth wall at the right is the same natural cliff as the rest, broken by ledges with a few small firs, ferns and grass. The slope above the temple is rich and overgrown: firs and rust-orange larches, saplings, dark low shrubs, rust-coloured ferns, moss cushions, fallen trunks and boulders, with two leaning broken pillars and a piece of low wall half buried among them. Behind, the forest and mountain rock with a little old snow far away. Overcast late autumn sky, cold diffuse daylight, soft even light without hard sun shadows, damp air. Muted earthy palette: stone grays, silver bark, mossy greens, earth browns, rust leaves; no saturated colors. No statues, no carved faces, no writing, no jungle plants, no hanging vines, no lush bright green, no towers, no stairs, no built bridges, no railings, no wooden beams, no light coming from inside, no waterfall, no fire, no smoke, no animals, no people, no text, no watermark, no logo, no frame. Wide 16:9 composition.
```

### U4 — From where the ledge lands

Input: `refs/U4 landing ref.png`, then the accepted `U1 face.png`. Save as `U4 landing.png`.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Edit the first input image: keep exactly its framing, camera height, perspective and composition, and the place and size of the rock, the openings, the trees and the roots. The second image shows the same place painted from another side and is a material reference only: copy its masonry, roots, bark, rock, plants, light and colours, never its camera or layout. The smooth single-coloured shapes of the first image are rough placeholders: replace every one of them; no flat single-coloured surface, no smooth tube and no plain box may remain. View at eye height from the end of a rock ledge, looking along a narrow terrace on a sheer cliff at the front of an ancient temple that the mountain has swallowed. The grey-green shapes are the temple front: great fitted blocks of grey stone with worn rounded edges and open joints, a broken stepped cornice, a dark doorway with a heavy stepped frame, flat pilasters, small dark square windows, one worn band of plain geometric pattern, with dark moss, pale lichen and black water streaks. The cliff's rock has flowed forward over its right end and over its roof with a ragged edge. The beige shapes are the roots and trunk of one giant ancient beech standing on the roof: smooth pale silver-grey bark, roots as thick as a man pouring down the front like melted wax, flattened on the stone, forking and fusing, with a dense net of thin rootlets between them, splitting the cornice, running across the terrace and over its edge, and thinning out into cracks; no sawn ends, no root ending in the air. Further back on the left a smaller beech grips the cliff above a window hole in the rock. The grey boxes on the terrace are fallen temple blocks, broken, chipped, of different sizes, mossy and half sunk in dark earth. The terrace is dark earth with fallen rust-coloured beech leaves, moss, straw grass, rust-coloured ferns and a little dry heather. Above, between the rock and the sky, firs and rust-orange larches, moss, low shrubs and a leaning broken stone pillar. In the distance on the left snowy mountains. Overcast late autumn sky, cold diffuse daylight, soft even light without hard sun shadows, damp air. Muted earthy palette: stone grays, silver bark, mossy greens, earth browns, rust leaves; no saturated colors. No statues, no carved faces, no carved figures, no writing, no jungle plants, no hanging vines, no lush bright green, no stairs, no railings, no wooden beams, no light coming from inside, no fire, no smoke, no animals, no people, no text, no watermark, no logo, no frame. Wide 16:9 composition.
```

### U5 — The hall

Input: `refs/U5 hall ref.png`, then the accepted `U1 face.png`. Save as `U5 hall.png`.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Edit the first input image: keep exactly its framing, camera height, perspective and composition, and the place and size of the walls, the square pillars, the doorways, the heap of blocks and the big roots. The second image shows the outside of the same building and is a material reference only: copy its masonry, its moss, its root and bark colours, never its camera or layout, no sky and no cliff from it. Every smooth single-coloured surface of the first image is a rough placeholder: replace every one of them; no flat single-coloured surface, no smooth tube and no plain box may remain. View at eye height inside a low ancient stone hall cut into a mountain, just behind its entrance, in cold half-darkness. Square stone pillars with plain stepped capitals and bases carry a low ceiling of huge stone slabs, one of them broken. Walls of great fitted blocks of grey stone with worn edges and open joints, one worn band of plain geometric pattern at shoulder height; in places the wall has fallen and the bare rock of the mountain bulges through it. Through a wide crack in the ceiling a massive bundle of pale beech roots pours down into the room beside the viewer, as thick as a tree, twisted, fused together, and spreads over the floor in all directions; other roots crawl along the underside of the ceiling, wrap round the pillars, hang down the walls in a net of thin rootlets and push the stones apart; smooth pale silver-grey bark, every root thinning out into a joint or into the earth, no sawn ends, no open hollow ends. At the back a dark doorway with a heavy stepped frame, blocked by a heap of fallen broken blocks and earth. On the left a low dark opening leads into a side corridor. The floor is large worn slabs, heaved up by the roots, with dark earth, drifts of old rust-coloured beech leaves, small rubble, moss only where the daylight falls and a shallow puddle. Light: only weak cold grey daylight, falling softly through the crack in the ceiling onto the roots and coming from the entrance behind the viewer; the back of the hall and the corridor sink into darkness, but the shapes stay readable. Muted palette: stone grays, silver bark, mossy greens, earth browns, rust leaves; no saturated colors. No statues, no carved faces, no carved figures, no writing, no altar, no coffins, no furniture, no treasure, no jungle plants, no hanging vines, no lush bright green, no wooden beams, no torches, no fire, no candles, no glowing light, no hard light rays, no smoke, no animals, no people, no text, no watermark, no logo, no frame. Wide 16:9 composition.
```

### U6 — From above

Input: `refs/U6 overview ref.png`, then the accepted `U1 face.png`. Save as `U6 overview.png`. **For a retry give the capture alone.**

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Edit the first input image: keep exactly its framing, camera height, perspective and composition, and the place and size of the cliffs, the openings, the trees and the rock ledge. The second image shows the same place painted from the front and is a material reference only: copy its masonry, roots, bark, rock, overgrown slope, light and colours, never its camera or layout. The smooth single-coloured shapes of the first image are rough placeholders: replace every one of them; no flat single-coloured surface, no smooth tube and no plain box may remain. View steeply down from high above a mountain gorge onto a cliff that has swallowed an ancient temple. In the middle a narrow terrace of dark earth with rust-coloured leaves, and behind it the low temple front with its dark doorway, its roof gone under rock, moss and the huge spreading root foot of a giant pale beech, whose bare crown fills the middle of the picture. To the left, in the living rock, two ragged holes with a piece of old wall and a dark window, one under the roots of a smaller beech; to the right a third beech leaning out with its roots spread over the rock, and further right one more ragged hole in the natural cliff with a small dark window behind it. Below the terrace at the right, natural standing rocks with flat mossy tops and dark open gaps between them, then a natural broken rock ledge. The slope above the temple fills the upper half and is rich and overgrown from edge to edge: firs and rust-orange larches, young beeches and saplings, dark juniper and bilberry shrubs, rust-coloured ferns, dry heather, thick moss cushions, drifts of leaves, fallen mossy trunks and boulders, and among them the sunken stones of the temple's upper storey: two leaning broken square pillars, a line of low broken wall and scattered cornice blocks that hint at the size of the building under the ground. All the rock is one continuous mountain, the same grey stone, in big thick uneven beds with deep cracks, damp streaks and lichen, varied in size, never a repeating wave pattern, without any straight edge or seam. Overcast late autumn sky light, cold diffuse daylight, soft even light without hard sun shadows, damp air. Muted earthy palette: stone grays, silver bark, mossy greens, earth browns, rust leaves; no saturated colors. No statues, no carved faces, no writing, no jungle plants, no hanging vines, no lush bright green, no towers, no stairs, no built bridges, no railings, no wooden beams, no paths, no light coming from inside, no waterfall, no fire, no smoke, no animals, no people, no text, no watermark, no logo, no frame. Wide 16:9 composition.
```

### U7 — Night, from the ledge

Input: the finished `U4 landing.png`, alone. Save as `U7 night.png`.

```
Environment concept art for a dark medieval fantasy RPG in the style of Gothic 1 and 2, realistic and grounded. Edit the input image: turn this day scene into a clear cold night. Keep exactly the same framing, camera, perspective and composition, and every rock, root, tree, stone block, opening and plant exactly where it is and as it is; add nothing, move nothing, remove nothing. Only the light and the sky change. Light: night under a high half moon behind thin torn clouds, a few faint stars. Weak cold blue-grey moonlight comes from the upper left and behind the viewer, catches the tops of the pale beech roots, the edges of the stone blocks and the worn edge of the terrace, and leaves deep soft shadow between the roots and under the cornice. The doorway and the windows are completely black. The distant snowy mountains are a dim pale shape and a little mist lies in the gorge. Dark, but the shapes stay readable, as in a game at night. Nothing is lit: no torch, no fire, no lantern, no light coming from inside, no glowing plants, no magic. Muted palette: blue grays, dull silver bark, near-black greens and browns; no saturated colors. No animals, no people, no text, no watermark, no logo, no frame. Wide 16:9 composition.
```

## Verdict log

| View | Date | Kept? | Notes (Carry / Ignore / Differs from) |
|------|------|-------|---------------------------------------|
| U1 (first pass) | 2027-01-01 | No | From the capture. Carry: the roots over the middle front, the dark doorway, the cornices. Ignore: side roots painted as sawn poles, the building as separate boxes |
| U1 (second pass) | 2027-01-01 | No (user: bury the left part) | Second pass, made from the first pass. Carry: all roots now belong to a tree. Still wrong: the left part is two boxes with straight roofs, a straight rock seam at the right above the ledge |
| U1 (third pass) | 2027-01-01 | Look accepted by the user: "look of the ruin is fine, there should be more trees and details in the upper part. Rest is good" | From a new capture: one rock skin over the left part with two ragged holes, broken cornice, roots laid on the surfaces, no seam by the ledge. Carry: rock closing over the masonry, rough old wall round the left windows, root net, moulded cornice and pilasters. Ignore: the neat cubes on the terrace, the bark change where trunk meets root |
| U1 | 2027-01-01 | Accepted (the user chose to plan from the five good views) | Same ruin, upper slope planted. Carry: firs and larches down to the ruin's roof, shrubs, ferns, moss, sunken stones. Ignore: as above, and the dark lower half of the right beech |
| U2 | 2027-01-01 | Accepted (the user chose to plan from the five good views) | Reads well from the camp: the pale root fan is what catches the eye. Carry: the forest band, three trees of different sizes. Ignore: the small regular rock pattern of the right cliff, its flat top, the black slots between the standing stones |
| U3 | 2027-01-01 | No, not redone (user) | Failed composition: parts of U1 pasted over the view, a fourth tree, trees at two scales, a straight seam at the far right. Carry only: the window hole in the right cliff |
| U4 | 2027-01-01 | Accepted (the user chose to plan from the five good views) | The best exterior. Carry: roots as thick as a man over the door, cornice and band behind them, rock flowing over the right end, leaves, fern and heather on the terrace. Ignore: the row of even blocks along the edge, root tips hanging free |
| U5 | 2027-01-01 | Accepted (the user chose to plan from the five good views) | Carry: trunk-thick roots through the broken ceiling, roots round the pillars, stepped capitals and door frame, band at shoulder height, leaves and puddle. Ignore: the peeling bark (beech is smooth), one or two cut root ends on the floor |
| U6 | 2027-01-01 | No, not redone (user) | Failed: kept U1's camera in place of the view from above, and doubled the trees |
| U7 | 2027-01-01 | Accepted (the user chose to plan from the five good views) | Mood and sky only: the ground and the larches are still lit as by day. Judge the night in Play |

Nano Banana 3, 20 credits an image, 200 spent (four passes of U1, one of each other view). **Lessons:**

- The model keeps the placeholder outlines even when told to change them. What must look broken or swallowed has to be
  broken and swallowed in the massing first; roots in the massing only where they start from a tree.
- The accepted look as second image works when its angle is very different (U4, U5). When it shows the same front from a
  similar angle (U3, U6), the model mixes the two pictures: give the capture alone there.
- A night version made from the finished day painting keeps every shape, but stays too bright.

---

## Build plan (2027-01-01, agreed by the user)

**Pipeline:** a generated prefab of its own, `PassRuins`, with a place command: `models/pass ruins/Source~/build_pass_ruins.py` (Blender, headless) → FBX and parts
file → `PassRuinsBuilder` → `Tools/World/Place Pass Ruins`. It leaves `MountainPass`, whose four `Ruins*` pieces go (3,206 triangles): later work on the rooms
then never renumbers the bridge, the gate or the opening's rock.

**Plan** (world x, z; floor y 60; x grows to the east, which is the left in U1)

| Part | Where | Size |
|---|---|---|
| Front | (−687, 69.5) → (−655, 75.5) | Masonry shows from x −682 to −665, 5 m high; the cliff covers the rest |
| Doorway | x −674, through 3 m of wall and rock | 2.2 × 3 m |
| Terrace | in front, to the brink | 6 m at the ledge's end, narrowing to nothing at the east end |
| Hall | x −678..−668, z 57..68 | 10 × 11 m, 4.2 m high, four pillars, roof crack with the root bundle |
| West room | x −686..−680, z 58..64 | 6 × 6 m, half filled by rock and roots |
| East corridor | x −668..−661, z 61..63.2 | 2.2 m wide, from the hall's east doorway |
| Window room | x −661..−655.5, z 61..72 | Behind the left windows of U1 |
| Chamber over the gorge | x −654..−649.5, z 70..76.5 | The window seen from the camp |
| Back door | x −673, z 57 | Blocked by fallen blocks: where the user's deeper interior can start (a terrain hole from there on) |

Windows: sill 1.5 m over the floor, roots and broken bars across, no opening wider than 0.4 m.

**Pieces** (`PassRuins/Pieces/`)

| Piece | Moved by hand? |
|---|---|
| `Cliff` (rock over the front, the roof over the rooms, the join to the ledge), `Front`, `Hall`, `WestRoom`, `Corridor`, `WindowRoom`, `GorgeRoom` | No: they fit each other and the ground |
| `Beech_Door`, `Beech_East`, `Beech_Ledge` (foot, roots and crown, one tree each), `HallRoots` | No: the roots lie on the stone |
| `Block_01` to `Block_12`, `BackDoorRubble`, `Upper_Pillar_1`, `Upper_Pillar_2`, `Upper_Wall` | Yes, freely (a block by the brink: run the check again) |
| Firs, larches, shrubs, ferns on the roof (`PassRuins/Plants/`) | Yes |

**Triangles** (close up): cliff and roof 16,000, front 11,000, rooms 18,000, roots outside 18,000, roots inside 10,000, blocks and upper stones 2,000 =
**75,000**. Far copies of cliff, front and roots for the view from the camp, about 20,000. Not counted: the three kit crowns (13,700 each close up, 1,100
far; they need a lighter close copy) and at most 60 trees and shrubs, which have far copies already.

**Ground:** the ruins' shelf becomes [−669, 65.5, 38, 23], `cut` 1.2: it ends at z 54 and the mountain rises behind it. Stony ground on the terrace, a worn line from the
ledge's end to the door, leaves and ferns at the wall's foot, no grass indoors.

**Gameplay:** one goblin wanders on the terrace, one sleeps in the window room beside the chest. The hall lies between them.

**Differs from the artworks:** no hanging root tips, no row of even cubes on the terrace, smooth bark in the hall, and the small regular rock pattern of U2's right cliff becomes
big uneven beds.

**Order:** the north-arm work is committed first (it shares `pass.json`, the pass terrain and the scene) → ground → model and its check → old ruins out → prefab, place, chest and
goblins → tests → rebake → captures by day and at 23:00 in Play → **pause**.

---

## As built (2027-01-02)

Pictures: `Artworks/Starting area/Pass ruins/built/` (U1–U15, by day and with a torch at 23:00). The user accepted the look on 2027-01-02, after having the cliff west of the ledge beech redone.

**Differs from the build plan**

- 71,446 triangles, split otherwise: cliff 21,000 (the cliff now runs west to x −737, past the ledge), roots outside 27,900, roots in the hall 9,800.
- The chamber over the gorge is smaller, x −654..−650.2, z 69.6..74.9. No fallen leaves or puddle in the hall.
- Cliff west of the ledge beech: gullies, ribs and uneven benches, rough only in patches, and it sinks under the mountain's real slope.
- After the look was accepted, to close three ways up it that the play test found: its lowest 8 m are sheer and the gullies hang above them, its west end is a slanting buttress, and a mat of roots lies over the hall's crack.
- The mountain round the shelf moved with it: 4 to 10 m higher to the south, the gorge's wall east of the ruins (x −656..−620, z 48..80) up to 20 m lower. Two crags there were lowered onto it.

**Left as they are, seen in the pictures:** trunks a little darker than their roots, a bright wall in the passage by day, plain boxes for fallen blocks.

**For the interior's design:** rooms, spots and doorways are in `PassRuins.json`; the hall's blocked back door (x −673, z 57) is where more rooms can start. Without a lamp the rooms are black at night but for the torch.
