---
description: Build one site of a designed area from graybox to final quality — site survey and program, concept pack (massing captures, image-to-image prompts, build brief), the user's artworks and verdict, then the build from kit props and script-built Blender models, and its ground (terrain paint, grass, clutter, decals)
argument-hint: <site, e.g. "canteen" or "the dock guard post"> [phase: survey | concepts | build] (empty = ask)
---

Your task is to take one **site** of a scene (a building, a corner, a stretch of wall) from graybox to final look,
through the workflow of the Area 1 art pass: `spec-area-1-home-yard-beauty-corner`, `-home-yard-pass-2`,
`-warehouse-concept-pack` / `-warehouse-rebuild`, `-palisade-rebuild`, `-broken-stretch`, `-canteen-cookhouse`,
`-guard-post-yard`. Each of them **decided what the place is and holds, fixed its look with concept art painted
over captures of the real site, then built it from kit props and script-built Blender models**, with the user
judging at two pauses. Since the guard post, a build is made of **pieces the user can move by hand** in the scene
(Step 6 → Pieces): plan for that from the start, not as a rework after the second pause.

The site sits in a space designed at area scale by `/world:design-area`: its footprint, height, what it must
show and must not block come from that pass (the spatial doc's *Priorities* hold the queue of sites). A site in a
region still in blockout can be built, but say so in Step 2: its surroundings may still change.

The **ground** is part of the site, not a later pass. In Area 1 it came last, as its own concept pack and four specs
(`spec-area-1-camp-ground-pass`, `-camp-ground-clutter`, `-camp-ground-decals`, `-camp-decal-routes`): terrain layers
painted by rules, grass as terrain details, small kit pieces scattered as clutter, draped mesh decals for ruts, prints,
puddles and ash. Those tools now exist and are driven by one data file (`camp-ground.json`), so a site plans its
ground in the program, gets it painted in the same artworks, and lays it with the three ground tools once the build
stands (Step 6 → The ground). No new ground code is expected: a site pass adds **data**.

Work through the steps in order and **stop at every HALT**. The work is one quick spec (`gds-quick-dev`) in two
phases; this command supplies what goes in it. When `$ARGUMENTS` names a phase, check that the earlier phases are
done (spec `status`, the concepts doc's verdict log) and resume there.

**Never** call `generate_image` / OpenRouter. Concept art comes from **Tripo Studio** through Claude in Chrome
(`.claude/rules/tripo-studio.md`), 3D models from the Tripo MCP: both only after the plan and the cost are given and the
user says yes. Never edit kit materials, `hand-edits.json`, or anything inside a
tool-owned root by hand.

## Step 0 — Load the rules

Read in full (they are the source of truth; never restate them from memory):
- `Assets/_Game/Art/ART_DIRECTION.md`, `Assets/_Game/Art/Environment/Camp/CLAUDE.md` (wood, kit props, scale,
  weight, kit lights, custom Blender pieces, cloth, density), `.claude/rules/tripo-studio.md` (the image route) and
  `.claude/rules/meshy-mcp.md` (*Image to image*: prompt lessons, valid for any tool)
- `Assets/_Game/Editor/World/CLAUDE.md` (*Run order*, *Ownership*, *NavMesh bake*, *One-shot authoring commands*,
  *Play tests*, the *Checklist*) and `Assets/_Game/Scenes/CLAUDE.md`
- the scene's site file (`Assets/_Game/Scenes/STARTING_TOWN.md` for Area 1): the section for the site and its
  neighbours
- the closest precedent, as a model to copy, chosen by the pipeline it will likely need (Step 5):
  `CANTEEN_CONCEPTS.md` + `Prefabs/World/Cookhouse/CLAUDE.md` (a building with rooms and gameplay),
  `WAREHOUSE_CONCEPTS.md` + `Prefabs/World/Warehouse/CLAUDE.md` (a building fitted to rough ground),
  `BROKEN_STRETCH_CONCEPTS.md` (a dressed site owned by a tool), `PALISADE_CONCEPTS.md` (a long kit assembled by a tool)
- the model for **a build made of movable pieces**, whatever the pipeline: `GUARD_POST_CONCEPTS.md`,
  `Art/Environment/Camp/models/guard post/Source~/build_guard_post.py` (`Piece`, `GuardPost.piece` / `end_piece`),
  `Editor/World/GuardPostBuilder.cs` (`BuildPiece`, `Place`) and `Tests/EditMode/GuardPostPrefabTests.cs`
- the **ground**: `Art/Environment/Camp/GROUND_CONCEPTS.md` (its template's *Ground materials* sentence, the seven
  questions and the verdict's answers, which are the camp-wide defaults), `Editor/World/CLAUDE.md` → *Camp ground*,
  *Camp clutter*, *Camp decals* and *Run order*, and `docs/World/Areas/area-001/camp-ground.json` (each block's
  `_about`: zones, worn lines, spots, grass, the `clutter` block's caps / cells / recipes / anchors / areas, the
  `decals` block's routes)
- the **space**: the area's spatial design doc (`docs/World/Areas/area-001/spatial-design.md` for Area 1: landmarks,
  vistas, overlooks, sightlines, verticality layers, loops, its *Principles*) and its data `spatial.json`; run
  `python3 Tools/World/area_views.py check` once (terrain-only lines of sight; limits in the script's header)

## Step 1 — Pick the site and survey it

If `$ARGUMENTS` names no site, ask with `AskUserQuestion` (candidates: graybox sites from the site file and
`deferred-work.md`). Then measure the site through Unity MCP (`find_gameobjects`, `execute_code`), never from
memory, and write down:

- **What is there:** the graybox roots and their owner (which `Tools/World` builder owns the root, or hand-owned;
  `Editor/World/CLAUDE.md` → Ownership), footprints in world coordinates, the neighbours that touch it (huts, fence
  lines, flags, roads, rocks).
- **Who uses it:** NPCs whose routine spots, beds, stand spots or shops are inside (`NpcRoutineSpots`, `Data/NPCs/*`),
  interactables (stations, beds, containers), restricted areas, quest facts that name a place there
  (`quest_report`).
- **What must stay clear:** sight lanes, escort / patrol lanes and waypoints, walks NPCs use (ask a NavMesh path
  between the ends), doorways and steps rules (2.1 m × 1 m doorways, steps under 0.3 m, unless the site file says
  otherwise).
- **The ground:** heights over the plot (sample a grid; plots that look flat often rise 0.3–1 m at one end), what a
  level cut would cost, and whether a terrain change is outside a builder's reach.
- **The ground cover:** whether the plot lies inside a zone of `camp-ground.json` (zone share, or only the zones'
  outer window), which layers paint it today (sample the alphamap), the worn lines, wet / stony spots, clutter
  anchors and areas and decal routes that touch it, and the pieces under `CampGroundClutter` / `CampGroundDecals` on
  it (count them). Check that no hand edits are waiting to be captured (`CampGroundPainter` and `CampClutterScatter`
  guards): they would block every ground run of the build.
- **The space:** which landmarks, vistas, overlooks and sightlines of `spatial.json` touch the plot (a line crossing
  it, a view ending on it, a vista standing in it): `area_views.py eye X Z` from the plot's middle and from its tallest
  point lists what it sees and is seen by. Note the plot's height layer (*Verticality and layers*), its ways up and
  down, and whether it sits on a loop or a dead end.
- **Budget:** triangle count of what stands there today; for the ground, grass clumps, clutter pieces and triangles,
  and decals against `CampDecalRules.MAX_DECALS` (all of Area 1 shares one decal cap and one clutter cap per kind).

## Step 2 — The program: what this place is and holds (HALT)

Propose, in the conversation, short and concrete:
- **The place's story** (who built it, for what, how worn), in the voice of the concepts docs: it decides the build
  quality between the huts (poorest) and the warehouse (best built).
- **The program:** each structure with a footprint and rough sizes, the rooms, the openings, the dressing groups
  (work corner, yard, interior), the night lights, and what is gameplay (restricted part, station, bed, NPC spots
  that move with the build).
- **The ground program:** who walks where (each doorway to the fire, the lanes, a gate, a ramp foot) and so the worn
  lines; wet spots (drip lines, a wash table, low ground); stony ground (a gateway, a loading strip, the waterline);
  where grass survives (wall feet, corners, behind buildings) or the meadow outside; the litter and what it gathers
  round (ash and charcoal at fires, chips and bark at cut wood, straw by goods, stones at rock feet); the marks (cart
  ruts on cart ways, boot prints on walks, a puddle per wet spot, an ash ring per fire). Start from the camp-wide
  answers of `GROUND_CONCEPTS.md` and say only where this place differs.
- **The place in the space:** answer against the spatial doc's *Principles*: its silhouette from the camp and from
  the nearest vista or landmark line (does it add a landmark, or must it stay low to keep one?); its high point and
  who stands there (height means status); its **second way in** (a back door, a climb, water, night); whether it
  offers a view worth staging (compression, then release, and a marker that says "stop and look") or a fast way down;
  what it adds to a path or loop (a shortcut, a breadcrumb). A new landmark, vista, overlook or sightline is added to
  `spatial.json` here, as `candidate`.
- **What the artworks must settle:** the open look questions (walls, roofs, a key detail, how much dressing, night
  lights, a neighbour to move or not, and the ground questions the camp answers don't cover), numbered.
- **The views:** five to seven captures. Always one look-setting view (generated first), one view from the nearest
  vista, landmark line or sightline that ends on the plot (how it reads from afar), one overview from above,
  one night view; interiors when there are rooms.
- **Conflicts found in the survey** (a build that would block a sightline or a landmark's silhouette, a lane through the plot, a flag in front of a wall, ground that needs a cut, a
  worn line or decal route that will cross a new wall, a plot outside every ground zone) and the plan change each
  suggests.

Ask the open choices with `AskUserQuestion`. **HALT** until the user agrees the plan.

## Step 3 — Write the spec

Run `gds-quick-dev` with the agreed plan. Slug `spec-<area-prefix>-<place>` (e.g. `spec-area-1-canteen-cookhouse`).
Title: `'<Area> <place>: concept pack, then <what is built>'`. Context: the files of Step 0. Its frozen block takes
the shape the precedents converged on:

- **Approach:** "Two phases. First a concept pack: captures of the site with temporary massing shapes,
  image-to-image prompts and a build brief, then a pause while the artworks are generated (Tripo Studio, Claude in
  Chrome) and the user judges them. Then the
  build, from existing kit assets and Blender (MCP) models."
- **Always:** the agreed plan with world coordinates; the gameplay rules (restricted parts and their owners, stations
  reachable without trespass, moved spots and beds still working); build quality and materials (`M_Camp_*` on kit
  textures, rules of `Camp/CLAUDE.md`, kit materials never edited, kit props size-checked); night lights with
  `ClockNightLight`; doorway / step sizes; on the NavMesh; lanes kept clear; ownership (which tool owns the root, run
  order unchanged; one script as the only source of sizes **and of each piece's first pose**); **built as pieces the
  user can move, turn or switch off by hand** (Step 6 → Pieces: a pose saved through the Hand Edits window wins over
  the script's; gameplay objects follow the pieces as they stand in the scene; restricted areas are hand-owned once
  built); **two pauses** (after the concept pack, after the first build is captured by day and at 23:00 in Play);
  rebake the NavMesh (`StartBakingSurfaces`, check for a `... 1.asset`), save the scene; **the ground as data** in
  `camp-ground.json` (the zone, worn lines, spots, clutter anchors and areas, decal routes, with world coordinates),
  laid by the existing tools after the build in the documented order (paint → scatter → decals), clutter anchors
  given by the **piece paths** (`<Root>/Pieces/<name>`) so litter follows a moved piece, hand edits captured before
  every ground run, no change to paint, grass, clutter or decals outside the plot.
- **Ask First:** any image or 3D model generation (cost and plan first); moving a neighbour, flag, lane or waypoint;
  terrain changes outside the plot; a triangle budget (precedents: 40,000–60,000 for a building or site); anything
  restricted beyond what was agreed; for the ground: a new terrain layer (the set stops at 8), a new grass mesh or
  detail resolution, a new clutter mesh or more than ≈ 900 clutter pieces in all, a new decal texture, raising a cap
  (`caps`, `MAX_DECALS`), grass in a part of the valley no zone covers.
- **Never:** what belongs to later specs (loot, locks, new NPC routines, dialogue, quests); other areas;
  `generate_image` / OpenRouter; hand-placed art inside a tool-owned root; editing `hand-edits.json` (the user saves
  moves through the Hand Edits window); the URP Decal renderer feature (it crashed the user's GPU: decals are draped
  meshes); editing `camp-ground-edits.bin` or `camp-clutter-edits.json` by hand; colliders on clutter; hand-placed
  pieces under `CampGroundClutter` or `CampGroundDecals` (the tools own those roots).
- **I/O matrix:** first run, rerun (same poses, no duplicates, no new assets), model or material missing (nothing
  changes / graybox fallback, an error naming what is missing), the gameplay rows (trespass, station, routine), and
  the hand-edit rows: a piece moved by hand, then the place command rerun (the bed / spot / station follows it; an
  edited restricted area is left as it is); the ground rows: paint, scatter and decals rerun (identical), a piece
  moved then the ground rerun (grass and its litter follow it; worn lines and decal routes don't, they are world
  points), uncaptured ground hand edits (the run refuses), a clutter anchor path gone (a warning, the rest placed).
- **Tasks:** phase 1 (captures, concepts doc, **pause**), phase 2 (Blender script, materials, builder / place
  command, tests, scene run + rebake, the ground: `camp-ground.json` + paint + scatter + decals + their tests,
  captures, **pause**, play test, docs).

## Step 4 — Phase 1: the concept pack (HALT)

**Captures** (nothing saved in the scene):
1. Hide the graybox pieces the build replaces. Under one temporary root, add **massing shapes** for the plan:
   primitives at the planned sizes, each family in one flat unlit-looking colour (walls mid-brown, roofs grey-brown,
   stone grey, carpentry light orange-brown, barrels pale yellow cylinders, sacks off-white flattened balls, crates
   dark brown, food dark red, lights a small yellow box). Keep the table of colours: it goes in the doc.
   Hide the clutter pieces and decals that lie on the plot (they will be laid again for the new layout); leave the
   terrain paint and grass as they are: the prompts repaint the ground.
2. Level the ground in memory if the build will cut it (restore the heights afterwards).
3. Add a temporary sun (edit mode has no runtime ambient), place a camera per view and render 1920 × 1080 to
   `Assets/_Game/Art/Artworks/<area folder>/<Place>/refs/<ID> <view name> ref.png` (IDs: one letter for the place
   and a number, e.g. `K1`, `W3`). Look at each image (`Read`) and retake any that is unclear.
4. Reload the scene without saving, restore the terrain heights, and check that `git status` shows no scene change.

**The concepts doc** `Assets/_Game/Art/Environment/<folder>/<PLACE>_CONCEPTS.md`, with the sections of
`CANTEEN_CONCEPTS.md`, in this order:
- header (read-when line, the rules it follows, the spec), what the place was before;
- *The place* (story and program) and *What the artworks should settle* (Step 2's questions);
- *How to generate*: input image, template + view paragraph, save name beside `refs/`, **look-setting view first**,
  then the accepted look-setting artwork as a second reference image for the others with the sentence
  `The second image is a material and construction reference only: copy its wood, roof and details, never its camera or layout.`;
  which views replace the light line (interiors, night); the **placeholder colour table**;
- *Template* (one code block, kept verbatim, `{VIEW}` the only slot): style line (Gothic 1 and 2, realistic and
  grounded); the repaint rules (keep camera, composition, positions, sizes; name the finished real objects to keep;
  every smooth single-coloured shape is a placeholder; add, move or remove no building); `{VIEW}`; the materials
  paragraph mapping each placeholder colour to its real object in `ART_DIRECTION.md` vocabulary; the **ground
  paragraph**, `GROUND_CONCEPTS.md`'s *Ground materials* sentence copied verbatim (trampled earth, mud, grass, litter
  lying flat, darker and grassier at wall feet) unless the program changed an answer; the light line (overcast, cold
  diffuse daylight); the negative line (banned materials, the ground bans of `GROUND_CONCEPTS.md`: no cobbles, no
  paving, no laid gravel paths, no lush green, no snow; no new people, no text, …, `Wide 16:9 composition.`);
- *Views*: per view, input file, save name, a paragraph that describes **only what that view shows** (meshy-mcp.md:
  every object a prompt names gets painted), **its ground included**: which worn lines cross it, the wet spots, the
  stony ground, where grass stands, which litter lies by which object, the ruts / prints / puddles / ash rings in it;
  and light-line replacements for interiors and night;
- *Build brief (facts the build keeps)*: a size table in world coordinates, then the constraints (lanes, ground cut,
  things that move with the build, things removed, owner rules), then the **ground brief**: the zone (new, widened or
  existing), each worn line and route as points from doorway to doorway, the wet and stony spots, the clutter anchors
  (which piece, which recipe) and areas, the decal routes and their kind (ruts / prints);
- *Verdict log*: a table `View | Date | Kept? | Notes (Carry / Ignore / Differs from)`, empty.

Add a pointer to the doc in the folder `CLAUDE.md` (e.g. `Camp/CLAUDE.md` header) and tick the phase-1 tasks.

**HALT:** give the user the doc and the refs folder, and offer to generate the artworks in **Tripo Studio** through
Claude in Chrome (<https://studio.tripo3d.ai/fr/workspace/generate-image>; steps in `.claude/rules/tripo-studio.md`):
Nano Banana Pro, 16:9, one image per view, with the cost the page shows, the total and the retries allowed. They may
also generate them with their own tool. On their yes, generate the look-setting view first from its capture alone and
**stop for their verdict on it**; then the others with the capture first and the accepted look-setting result second,
the template's second line reading "Edit the first input image: keep exactly the same framing … add no object where the
first image shows none". Save next to `refs/` under the doc's names, as real PNGs.

## Step 5 — Verdicts and the build plan (HALT)

Look at every artwork (`Read`), fill the verdict log (Carry / Ignore / Differs from), and propose an answer to each
numbered question from the images, ground ones included (`GROUND_CONCEPTS.md` → *Answers to the seven questions* is
the shape). Turn the ground answers into the ground brief's data: worn lines and their widths (1.5–2.5 m), spots,
grass where the images show it, litter anchors and areas, decal routes. Then choose the **build pipeline**, one of the
four the precedents used:

| Pipeline | When | Precedent |
|----------|------|-----------|
| **Dresser** — kit props + small custom Blender pieces, placed by one editor tool into one group | Yards, interiors, small structures the kit or a small model can cover | `HomeYardDresser`, home yard passes |
| **Generated prefab + place command** — one Blender script → FBX + parts file (`.json`) → builder → prefab; a `Tools/World/Place …` command removes the graybox, levels the ground, places prefab and dressing, moves gameplay objects | A hand-owned building with rooms or gameplay | `CookhouseBuilder`, canteen |
| **Generated prefab as a tool's root** — as above, but the owning builder (Sites, Camp Edge) instantiates the prefab under the same root name; fitted to a ground capture (`Capture … Ground`) | A building inside a tool-owned root, on rough ground | `WarehouseBuilder`, warehouse |
| **Parts-file layout or kit, assembled by the owning tool** — the script models only shaped pieces, each on its own pivot, and writes where each goes; the tool fits them to the ground on every run | Long or ground-following pieces, sites rebuilt by a tool | palisade, `BrokenStretchBuilder` |

Whichever pipeline is chosen, the build is **split into pieces** (Step 6 → Pieces). Present the decisions, the
pipeline, **the list of pieces** (what moves as one: a house with its interior, a lean-to, each fence run, a gateway,
each yard element), the ground plan (what changes in `camp-ground.json`, and the counts it adds against the caps)
and anything the build will deviate from in the frozen text. Record the user's answer under the
verdict log (*Decided by the user on <date>*). **HALT** until they agree.

## Step 6 — Phase 2: the build

Follow the precedent's own `CLAUDE.md` pipeline. Rules all of them shared:
- **One script is the only source of sizes.** `Art/Environment/<folder>/models/<piece>/Source~/build_<piece>.py`
  (run headless `blender -b -P`, or in a session `runpy.run_path(path, run_name="__main__")`) writes the FBX, the
  parts file (colliders, walk surfaces, Not Walkable volumes, light points, anchors for spots / stations / beds /
  restricted boxes, `centre`, triangle counts) and the `.blend` (result only; parts file before the `.blend`).
  Builders and tests read the parts file; any size written twice is listed in the prefab's `CLAUDE.md`.
  Reuse the warehouse script's helpers as a library (one wood) rather than copying them.
- **Pieces: everything the user may want to move is its own object.** Copy the guard post (Step 0), not the older
  single-mesh prefabs:
  - *In the script,* every element is built inside `piece(name, world x, world z, yaw)` … `end_piece()`: modelled
    round its own origin (on the ground where it stands; a house's origin on its floor), never merged into a shared
    `Yard` / `Fence` mesh. Whatever is recorded meanwhile belongs to the piece: its meshes by part name (`Frame`,
    `Walls`, `Roof`…, each with how it meets the bake: walk / Not Walkable / ignore), walk surfaces, colliders,
    Not Walkable volumes, lanterns, lights and kit props, all in the piece's frame. Nothing is left outside a piece.
    One piece = what must move as one (a house with its interior and hearth light; a lean-to; each fence run; a
    gateway with its lantern; each yard element down to a stump). Two children of a piece never share a name (a
    `Floor` mesh and a `Floor_Walk` box).
  - *The parts file* lists `pieces` (name, position and yaw in the prefab's frame, meshes, the boxes, lights, goods)
    plus the anchors. Give every anchor a gameplay object needs **in the frame of the piece it belongs to** (a bed in
    the house's frame, a stand spot in the shelter's), not only in the world.
  - *The builder* makes one object per piece under `<Root>/Pieces/<name>` with meshes, boxes, volumes and lights as
    its children; kit props are added under their piece too, so a pot moves with its fire. The root holds `Pieces`
    and nothing else.
  - *The place command* reads the pieces **as they stand in the scene** (`piece.TransformPoint(anchor)`), so the
    user reruns it after moving a house or a shelter and the bed, chest, station or spot follows.
  - *Restricted areas* are hand-owned child boxes under `RestrictedAreas/RA_<Place>`: the command builds them from
    the script's boxes **only when the area does not exist**, and a separate `Tools/World/Reset … Restricted Area`
    rebuilds them on request. They do not follow a moved fence: say so.
  - *In a tool-owned root* (Sites), a moved piece survives a run only through `Tools/World/Area 1 Hand Edits`
    (Scan, tick `<Root>/Pieces/…`, Save). If `hand-edits.json` pins the old graybox root of the same name, the tool
    seats the generated root again after applying the edits (`GuardPostBuilder.Seat`), and the stale rows are
    listed for the user to untick. Never edit that file by hand.
  - *The user's own additions* go under a hand-owned root outside the tool's (`Camp/<Place>`): create it, empty.
- Wood, UVs, materials, export axes, kit props, kit lights, cloth: `Camp/CLAUDE.md`. Count triangles of kit props
  before placing them in numbers: kit barrels (about 3,000 each), firewood stacks (6,000) and `SM_burlapSackA_a1`
  (6,500) broke the guard post's budget; a modelled barrel or stack is a few hundred.
- **Builders** validate everything (model, groups, materials, parts fields, scene anchors by rooted path) **before**
  changing anything; a bad input stops before saving or builds the graybox fallback, with an error naming what is
  missing. Reruns give the same poses with no duplicates and no new assets. They refuse in Play and Prefab Mode.
- **NavMesh:** Not Walkable modifiers on roofs, furniture, hearths and thin props, none on the frame (it cuts the
  floor at every post); dressing props out of the bake. Walk boxes separate from the visual decks.
- Ground cut by the place command → `Capture Area 1 Terrain Sculpt` (or the scene's capture) before any terrain run.
- **Tests** (`Assets/Tests/EditMode/<Piece>PrefabTests.cs` or `<Piece>Tests.cs`): doorway sizes read from the parts
  file, walk surfaces, clear lanes / spots (collider reach, not pivots), restricted box inside its room, lights carry
  `ClockNightLight`, malformed parts files refused without a throw; **every piece** stands where the parts file
  says and carries its own meshes (with the right bake modifier), colliders and light as children; an anchor given
  both in the world and in a piece's frame agrees with itself. The tests check the layout as the script builds it,
  not a hand-moved one: say so in the prefab's `CLAUDE.md`.
- In the scene: run the commands in the documented order, rebake, `read_console` (no errors, no kit-light warnings).
- **The ground**, once the build stands where it will stay (after the place command, any terrain / Camp Edge / Sites
  run and the rebake; the ground runs need no rebake: details have no colliders and both roots are NavMesh-ignored):
  1. *Capture first.* `Capture Area 1 Camp Ground Hand Edits`, then `Capture Area 1 Camp Clutter Hand Edits` (the
     build moved nothing they would take for a hand edit: both diff against what their tool laid last). Save the
     scene with the clutter file.
  2. *Data.* Edit `camp-ground.json` from the ground brief: widen a zone or add one (the painter keeps the old window
     inside the new one; the clutter only goes inside the zones' window), worn lines **measured from the built
     doorways** (`Pieces/<house>` as it stands), wet spots at the new drip lines, stony spots, clutter anchors on the
     piece paths with a recipe (`fire`, `basket`, `wood`, `goods`; `underCover` for a fire under a roof, `footprint`
     when the bounds include benches), areas for loose stone and rubble, decal routes (own `id` + `points`, `closed`
     for a ring; ruts and prints of one route share its points). Remove entries the build made stale (an anchor path
     that no longer exists warns on every scatter).
  3. *Run.* `Paint Area 1 Camp Ground` → `Scatter Area 1 Camp Clutter` → **save the scene** (scene and
     `camp-clutter-edits.json` go together) → `Place Area 1 Camp Decals` → save the scene. Read each run's log
     (counts and triangles per kind, decals placed, skipped anchors / decals) and `read_console`.
  4. *Check.* Look at the plot from above: no worn line or route through a wall, grass at the new wall feet and not
     on walked ground or under roofs, litter at the right anchors, no decal over a floor or a cellar hole. Run the
     EditMode tests `CampGroundRulesTests`, `CampClutterRulesTests`, `CampDecalRulesTests` (the last two read the
     project's `camp-ground.json`), plus the edits tests if the files changed shape.
- Captures from **every view by day** and the night view(s) **at 23:00 in Play** (lights can only be judged in Play),
  saved to `Artworks/<…>/<Place>/built/<ID> <view name> built.png`, ground included. Report the triangle total, the
  ground's apart (grass clumps, clutter pieces and triangles, decals and their triangles).

- **The space:** recapture the view from the nearest vista or sightline end (camera at the eye height `spatial.json`
  gives) and check each line that crosses the plot by eye: the script models terrain and trees only, so buildings
  and palisades are checked here. After a terrain change, rerun `area_views.py check`.

**HALT:** show the built captures beside the artworks (add a top-down capture: it shows spacing best), list every
Ask First item the build ran into (budget, ground cut, a moved neighbour) and every deviation, and **tell the user
how to adjust it themselves**: move, turn or switch off a piece under `<Root>/Pieces` (the piece, not a child) →
rerun the place command → adjust the restricted boxes if a fence or a building moved → Hand Edits window (Scan,
tick, Save) → rebake and save → **then the ground again** (capture its hand edits, repaint, rescatter, save, re-place
the decals, save): grass and anchored litter follow the moved piece, worn lines and decal routes do not (move their
points in `camp-ground.json`); add their own props under `Camp/<Place>`. For the ground by hand: paint or grass with
the terrain brushes in the zones, then `Capture Area 1 Camp Ground Hand Edits`; move, delete or duplicate clutter
pieces, then `Capture Area 1 Camp Clutter Hand Edits` and save the scene; decals have no capture: change the routes
in the data and rerun the placer. A change they ask you to make goes into the script (its constants are the pieces'
first poses), then script → prefab → tool run → place command → rebake → ground; a ground change goes into
`camp-ground.json`, then paint / scatter / decals. If the user changed the ground (flattened, sculpted), survey it
again before moving anything, capture the sculpt, and rerun scatter and decals (their pieces don't follow new
heights). Then the play test (`Editor/World/CLAUDE.md` → Play tests): walk every route,
push at walls and rails, gameplay rows of the matrix (trespass, station, NPC routine at its hours); on the walk, look
for clutter floating or sunk, decals climbing a step or showing through a floor.

## Step 7 — Review and docs

- Review through `gds-quick-dev`'s review step (blind hunter, edge-case hunter, acceptance auditor); patch, and log
  loopbacks you did not take for the user in the spec change log.
- Docs: *As built* in the concepts doc (every difference from the artworks and the brief); a new
  `Prefabs/World/<Piece>/CLAUDE.md` (pipeline table, frame and contract, the list of pieces and what each carries,
  **how to move a piece by hand** and what does not follow on its own (the restricted area, anything tied between
  two pieces, the ground), what a rerun discards, known limits) when there is a prefab; `Editor/World/CLAUDE.md`
  (the command, ownership, run order; the *Camp ground* / *Camp clutter* / *Camp decals* counts and costs when they
  changed); the ground: the place's ground in its concepts doc's *As built*, a dated paragraph in
  `GROUND_CONCEPTS.md` → *As built* pointing to it, `camp-ground.json`'s `_about` if a field's meaning changed; the
  site file; the spatial doc and `spatial.json` (a landmark, vista, overlook or sightline added, built, moved or
  blocked: its status and tables, then rerun `area_views.py check` and `map`); folder `CLAUDE.md` files of moved NPCs or systems; the root `CLAUDE.md` folder index; `deferred-work.md`
  for what was left.
- Spec change log: phase 1, artworks (who generated, credits), phase 2 deviations, user decisions at the pauses,
  review; files not named in a task line. Set `status: done`.
- Offer `/perso:commit` (one commit for the pack if it was committed separately, one for the build; the ground's
  data, edits files and scene go in the build's commit or one of their own, never split from each other).
