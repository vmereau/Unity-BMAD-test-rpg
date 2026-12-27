# Camp ground and huts: survey and plan

> **Status, 2026-12-27: approved ("Start East Court"), with the recommended option for all four choices. All seven steps are built: ground, huts and wood in all five districts.**
> Goal: each of the five worker districts can be told apart by its ground and its huts alone. Names, marks, landmarks and routes stay as they are
> ([camp-districts.md](camp-districts.md)); its step 3, *Wall values*, becomes part of this work.

![Plan from above](camp-ground-huts-plan.jpg)

![Ground sections, hut shapes, wood tones](camp-ground-huts-shapes.jpg)

## What stood there before

![Lanes today, in colour and grey](camp-ground-huts-before.jpg)

**29 of the huts are one shape**: 3 × 3 m, 2.5 m eave, about 3.8 m to the top. The seven prefabs differ only in the doorway's side, the roof's overhang and the
gaps between boards. Four more are graybox. The buildings made for each district do differ in shape, but every one of them uses the same wood.

| District | Copies of the one hut | Graybox huts | Its own buildings | Tied to the huts that would be replaced |
|---|---|---|---|---|
| Washing Yard | 12 | 4 | none | Tam's and Bren's beds and boxes, 2 marks, 3 washing-line poles, the tarps hung from three huts |
| Wretches' Corner | 2 | 0 | 4 shelf rooms, 3 alcoves, burrow, 4 hovels, lean-to | one quarryman's bed, 1 mark, the rag pole |
| The Warren | 8 | 0 | gallery with 3 huts, loft house, stilt hut, den, shed, lean-to | two timber workers' beds, 2 marks, the ox skull |
| East Court | 3 | 0 | bunkhouse, twin hut, long hut, shed | 1 real door, a bark roof and a canvas patch |
| Pitside | 4 | 0 | long room, Ketch's room, twin hut, den, boss's house | the market counter |

Every hut also has its own furniture under `Camp/WorkerHuts/Interior`.

**One wood.** `M_Camp_HutShell`, `M_Camp_HutShellDark` and `M_Camp_PoleWood` share one texture; the walls average a lightness of 35 out of 100 in all five districts.

**The ground is flat.** Walkable floor only (banks and holes left out), between its lowest and highest 1 %:

| District | Range today | Floor within 10 cm of one height | Range, recommended | Floor within 10 cm, recommended |
|---|---|---|---|---|
| Washing Yard | 0.26 m | 98 % | 0.83 m | 85 % |
| Wretches' Corner | 0.98 m | 79 % | 1.42 m | 54 % |
| The Warren | 0.67 m | 93 % | 1.53 m | 46 % |
| East Court | 0.07 m | 100 % | 0.89 m | 81 % |
| Pitside | 0.65 m | 87 % | 1.15 m | 70 % |

The dug-out part is real, but it only shows at the rim: banks of 4 to 6 m stand along the west and north walls, while the floor they were cut from is level at
y 0.5 to 0.6. The square and the canteen lie half a metre lower, at y 0.

## The idea

The camp was dug into the hill, and each group of men dealt with the ground in its own way. Each district gets **one ground shape** and **one way of building**.

> **The "Wood" column is history:** since `spec-camp-districts-lore-looks` (2026-12-27) the whole camp has one wood, and the districts differ by how their huts are built and kept
> ([camp-districts.md](camp-districts.md)). The moss huts and one loft hut gave way to two patched low huts and three log huts.

| | Ground | What it does for the player | Huts | Wood |
|---|---|---|---|---|
| **A Washing Yard** | A round hollow, 0.6 m deep, with the kettle at the bottom. Soft slopes, no steps | The fire is the lowest point, and every door looks down on it | *Row* (3), *Porch* (4), *Loft* (3); three kept | Dry brown, sackcloth patches, lightness 46 |
| **B Wretches' Corner** | Heaps of spoil under the hovels, 0.75 m up; a shallow rain gully from the bank to the square, crossed by planks level with the paths | The gully leads from the square to the shelf | *Slant* (1), *Prop* (1) | Bleached grey, 59 |
| **C The Warren** | The lane from the canteen sinks 0.65 m; the huts on its north side stand on banks, 1.4 m over it | You walk in a trench between walls, under the bridges | *Stack* (2), *Stilt* (2), *Moss* (4) | Damp, mossy roofs, 28 |
| **D East Court** | A sunk square, 0.85 m deep, lined with logs in two tiers; people sit on the lower one, a stool high; three stairs | The one regular, well-made place. You step down into it from the gateway | *Log* (3), round logs, bark roofs | Warm bark, 37 |
| **E Pitside** | Level (the rubble terrace was taken away after a playtest, 2026-12-27) | The gang fire lies under the boss's plateau | *Tar* (2), *Shop* (1), *Low tar* (1) | Tar, 18 |

30 of the 33 old huts go and 27 new ones take their plots. **Kept as they stand:** the player's hut, Hobb's, and Pim and Gerrit's. The districts' own buildings keep
their shape and place and only take the new wood. The square, the stage, the canteen and the gates do not change.

## Choices

**1. How strong the ground is**

| | Largest step | Moves | Risk |
|---|---|---|---|
| Light | 0.7 m | 93 m³ raised, 51 m³ lowered | Low, but most edges are knee-high and hardly show from the lanes |
| **Recommended** | 1.4 m | 183 m³ raised, 97 m³ lowered | Medium; the big buildings stay where they are |
| Strong | 2.2 m | 290 m³ raised, 153 m³ lowered | High: the Warren's and Pitside's own buildings need new stairs and posts, and roofs come within a jump of the log wall |

**2. The Washing Yard**

- **Recommended: the hollow only.** It moves the fire, its props and one pickup. No bed moves with the ground.
- **Hollow and raised back row** (0.5 m under the player's, Hobb's, and Pim and Gerrit's huts). It gives a better view from the player's door. It also moves four beds with a
  sleeper or the player in them, Hobb's box and stool, the tarps, the washing line and the end of the arrival walk.

**3. The huts**

- **Recolour only.** Five wood tones on what stands: no plot, bed or NavMesh change. The outlines stay identical.
- **Recommended: new huts on the 30 plots, and the new wood everywhere.** 13 shapes, about 17 models with their variations.
- **Also rebuild the districts' own buildings.** They already differ in shape, and it would put 40 or so beds and seats at risk for little gain.

**4. The trial district**

- **Recommended: East Court.** It is the flattest place in the camp, and it has the fewest ties: three huts, no bed on moved ground, no mark on a replaced hut, off the
  arrival walk. It tests every technique: digging, a lined edge, stairs, a new hut and the new wood.
- **The Warren** would show the largest change, but it has eight huts, two sleepers and a sight line to check.

## What moves with the ground

- **Terrain:** a new small tool reads the shapes from a data file and applies them to the live terrain, then the sculpt is captured. No full Terrain, Camp Edge or Sites run
  is needed, so the hand work a Sites run loses today is not touched.
- **After each district, in this order:** objects on moved ground put back down, wall feet (Wretches' Corner and the Warren only), camp marks, NavMesh bake, ground paint,
  clutter, decals.
- **On moved ground, recommended strength:**

| District | Beds | Of these, with a sleeper | Seats | Chests | Pickups | Fire |
|---|---|---|---|---|---|---|
| Washing Yard | 0 | 0 | 0 | 0 | 1 | 1 |
| Wretches' Corner | 6 | 5 | 1 | 1 | 4 | 0 |
| The Warren | 5 | 2 | 3 | 2 | 3 | 0 |
| East Court | 0 | 0 | 1 | 0 | 2 | 1 |
| Pitside | 2 | 0 | 2 | 1 | 0 | 0 |

## Risks and how each is handled

| Risk | Handling |
|---|---|
| NPCs climb a 0.75 m step, the player only 0.3 m | Every edge is a stair or slope both can use, or is closed to NPCs by a visible wall or lining. The player can still jump up |
| A raised roof gives a jump over the log wall | Nothing is raised beside the inner log wall; the same climb search as for the garrison after each district |
| Rebuilding a generated prefab silently breaks beds and seats | The new wood is set in the existing prefabs, not by a rebuild; every bed, seat and spot is compared with `HEAD` afterwards |
| The terrain has one point a metre, so it cannot draw a sharp edge | Logs, boards or rubble stand in front of every steep edge and hide the slope |
| Taller huts hide a landmark | The 298 lane points are measured again. The *Stack* huts stand just north of the ox skull, so that pole may need to grow |
| The arrival walk crosses the Wretches' Corner and Washing Yard | Both are done last, and the walk is played through each time |

## Build order

Each step ends with before and after captures from the same viewpoints, in colour and grey, and waits for a word.

1. **East Court, ground:** the relief tool, the sunk square, its lining and stairs, bake, paths checked.
2. **East Court, huts:** the *Log* hut three times, the district's wood on its four buildings.
3. **Pitside**, 4. **the Warren**, 5. **Wretches' Corner**, 6. **Washing Yard**: ground, then huts, one spec for each district.
7. **Whole camp:** landmarks measured again, a night walk for the sleepers, all EditMode tests, docs.

### Step 1 as built (2026-12-27)

![East Court, before and after](camp-ground-east-court-before-after.jpg)

- The floor is 4.9 × 5.9 m at y −0.38, 0.85 m under the court. Stairs: west to the gateway (2.3 m wide), north to the lane and south to the sleeping shed (1.4 m each).
- Moved with it: the fire, its three log seats, the stool, the firewood with the cartwheel, Ansel's seat, two pickups. Ansel's chopping block now stands in
  the open yard south of the square (13.2, 13.2); its old place is on the lining.
- From the gateway the square shows only as low log rails: its depth reads from the stairs and from inside. The wheel at the fire now sits lower and is harder
  to see from the gateway; the wheel on the pole still marks the district.
- Files: `camp-relief.json`, `Tools/World/Dig Area 1 Camp Relief`, `Prefabs/World/Groundworks/`. In greyscale: `camp-ground-east-court-before-after-grey.jpg`.

### Steps 2 to 7 as built (2026-12-27)

![Lanes, before and after](camp-ground-huts-before-after.jpg)

![From above, before and after](camp-ground-huts-air-before-after.jpg)

30 plots carry new huts in 13 shapes, and every district building wears its district's wood. In greyscale: `camp-ground-huts-before-after-grey.jpg`.

**Different from the plan:**

- **Pitside's terrace** was built at the south end, then removed: it was in the way and led nowhere.
- **The Warren's bank** carries only the two tall huts. The second mound is left out: the stilt huts give the height there. A deck and a stair lead up from the lane.
- **Wretches' Corner:** the heaps stand under three hovels only, not under the two huts by the square.
- **The ox skull** moved to the front of the tall hut, over the canteen way in.
- **The Wretches' mark** was drawn in soot while the boards were pale; it is limewash again.
- **The east yard's porch tarp** is gone: the hut there has its own porch.

Specs: `spec-camp-relief-east-court-ground`, `spec-camp-district-huts-and-ground`.

Cost in credits: none. Shapes come from Blender scripts, woods from the texture already in use.
