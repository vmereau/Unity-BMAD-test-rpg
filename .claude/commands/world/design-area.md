---
description: Design a region of the world at area scale — survey of the blockout, the region's brief and spatial program (landmarks, vistas, routes and loops, height layers, danger), the terrain and forest brief, then the terrain and massing build checked from every vista, and the queue of sites for the site-scale command
argument-hint: <region, e.g. "the hunting grounds" or "north bank"> [phase: survey | plan | build] (empty = ask)
---

Your task is to design one **region** of an area (a stretch of the valley: the hunting grounds, the ruins ridge, the
quarry plateau, a new wilderness) at **area scale**: what the region is for, how the player reads and crosses it, what
they see from where, and the shape of its ground and forest. You place **sites, landmarks and vistas as massing**, not
as finished builds: each site you place is later taken to final look, one at a time, by `/world:build-site`.

The brief is the area's spatial design doc (`docs/World/Areas/area-001/spatial-design.md` for Area 1) and its data
`spatial.json`: landmarks, vistas, overlooks, sightlines and the *Principles*. Its measurements describe the blockout;
its landmarks, vistas and sightlines are **targets**. Shape the terrain and the forest around them (raise a crest, cut a
scarp, open a clearing, cut a sight corridor) rather than placing them on whatever heights the blockout has.

Work through the steps in order and **stop at every HALT**. The work is one quick spec (`gds-quick-dev`) in two
phases (plan, then build); this command supplies what goes in it. When `$ARGUMENTS` names a phase, check that the
earlier phases are done (spec `status`, the verdict log in the spec) and resume there.

**Never** move, rebuild or reshape a site that is past graybox (a prefab from a site pass, a hand-owned root, the camp
ground) without asking: the camp's sightlines marked `exists` in `spatial.json` are binding. Concept
paintings come from Tripo Studio through Claude in Chrome (`.claude/rules/tripo-studio.md`), only after the plan and the
cost are given and the user says yes; never `generate_image`.

## Step 0 — Load the rules

Read in full (they are the source of truth; never restate them from memory):
- the GDD's *Level Design Framework*, *World & Exploration* and *Game Pillars* (`_bmad-output/gdd.md`): no map markers,
  danger communicated not blocked, every area has a reason to exist, reward exploration visibly, shortcuts matter
- the area doc (`docs/World/Areas/area-001-company-encampment.md`), `docs/World/world-index.md` (NPCs, quests and
  factions of the region), and the narrative docs it points to for the region's story
- the spatial design doc and `spatial.json`, then run `python3 Tools/World/area_views.py check` and
  `python3 Tools/World/area_views.py map <scratchpad>/before.png` (needs `pip install UnityPy numpy matplotlib`; limits
  in the script's header: terrain and trees only, the tree size is a guess)
- the layout: `docs/World/Areas/area-001/layout.json` (features, decisions, notes) and the zone planner
  (`area-001/planner.html`, published as the artifact linked from the area doc)
- `Assets/_Game/Editor/World/CLAUDE.md`: *Valley terrain* (what comes from `layout.json`, what is a constant in
  `Area1TerrainBuilder`: ridges, pads, cliffs, sight corridors, clearings), *Run order*, *Ownership*, *Climbability*,
  *NavMesh bake*, *Grading tools*; `Assets/_Game/Scenes/CLAUDE.md` and the site file (`Scenes/STARTING_TOWN.md`:
  *Remote sites*, *Quarry and Ruins 2*, and every section of a site the region touches)
- `Assets/_Game/Art/ART_DIRECTION.md` (fog, night, region identity), `Art/Environment/CLAUDE.md` and
  `ANCIENT_CIVILIZATION.md` (ruins, towers and markers of the old world), `.claude/rules/tripo-studio.md` and
  `.claude/rules/meshy-mcp.md` (*Image to image*: prompt lessons) if concept paintings are planned
- the walk times between sites (`_bmad-output/implementation-artifacts/spec-area-1-blockout-remote-sites.md` and
  `spec-area-1-blockout-camp-interior.md`)

## Step 1 — Pick the region and survey it

If `$ARGUMENTS` names no region, ask with `AskUserQuestion` (candidates: the regions the spatial doc's *Priorities*
and the map show as blockout). Then measure, never from memory:

- **The ground:** heights and slopes over the region (`area_views.py scan` for the best viewpoints, `eye X Z` for
  chosen spots), which terrain constant or `layout.json` feature makes each hill, ridge, pad or cliff, and the hand
  sculpt over it (`terrain-sculpt.bin`: a terrain run keeps it, so a reshaped ridge may still carry old sculpt).
- **The forest:** density and clearings (the map's tree dots), and the tree-free shapes the tool keeps there.
- **What is there:** sites and their state (graybox root owned by Sites, prefab from a site pass, hand-owned), roads
  and trails, fences, water, enemies and their routes (`Bandit`, spiders, wildlife), NPCs with routine spots or work
  there (`NpcRoutineSpots`, `Data/NPCs/*`), quests and facts that name a place there (`quest_report`).
- **How it is reached:** each way in from the camp and from neighbouring regions, its walk time, and whether it is a
  dead end. Which landmarks are seen along each way (`eye` at points along the route; a route with no landmark in
  view is where players get lost).
- **The spatial read:** every landmark, vista, overlook and sightline of `spatial.json` in or across the region; the
  region's height layers; which ways up cost effort and which are a walk (finding 2 of the Area 1 doc: on blockout
  ground, height usually costs nothing).
- **Fixed points:** what must not move (sites past graybox, quest geometry such as the goat track or the sealed
  cleft, binding sightlines, the NavMesh lanes NPC routines use).

## Step 2 — The region's brief and spatial program (HALT)

Propose, in the conversation, short and concrete:

- **What the region is for:** its fantasy in one line, who uses it (faction, work gang, wildlife, bandits), when in
  the story the player first comes and why, and what changes for later visits (Act changes, quest unlocks).
- **Danger:** how danger rises with distance from the camp and how the region tells it (bones, warnings, an NPC's
  line, a broken cart): never a wall. Where the elite or the region's hardest enemy lives.
- **The sites:** each site kept, moved or new, with its rough footprint, what it holds (quest hook, trainer,
  resource, secret, enemy), and its state after this pass (massing only). Every site has a reason to exist.
- **Landmarks:** the region's own secondary landmark (seen from its approach and from the camp side), and how the
  primaries stay in view. A landmark is a unique silhouette; none may rival a primary from the camp.
- **Vistas:** each vista in or above the region: where, its eye height, what it must reveal (names from
  `spatial.json`'s targets), how it is earned (the climb, the hidden path, the trust), its compression and release, its
  marker ("stop and look"), its reward, its fast way down, and its night view. Their order in the player's journey.
- **Routes and loops:** the main way through, the loop back (no long dead ends), each second way past a gate or
  guard, the shortcuts that open later, and the breadcrumbs that show a route (worn ground, cairns, a rope).
- **Pacing along routes:** something to see, take or meet every 20–40 s of walking (≈ 100–200 m at a run): list the
  beats along each route with their distance.
- **Height layers:** what stands high and who owns it, each way up and its cost, each drop and where it lands
  (water is the soft landing). Climbs the player must *not* make, and how they are stopped (`Climbability`: colliders
  and caps, never slope alone).
- **Night:** the region's lights, what a vista shows at night, which routes are safer or more dangerous after dark.
- **Conflicts** found in the survey (a vista hidden by the forest, a ridge too low for its distance, a route with no
  landmark, a binding sightline crossed) and the change each suggests.

Ask the open choices with `AskUserQuestion`. **HALT** until the user agrees the brief.

## Step 3 — Write the spec

Through `gds-quick-dev`: `_bmad-output/implementation-artifacts/spec-<area>-design-<region>.md`, its usual sections plus:
- *Brief* (Step 2 as agreed) and *Spatial program* (the landmark / vista / route / layer tables);
- *Terrain and forest brief* (Step 4's list), *Massing* (each placeholder, its size and colour, its owner root);
- *Checks*: the `area_views.py check` lines that must pass after the build, each vista's capture set, the walk tests
  (routes and times, climbs that must work and climbs that must fail);
- *Sites queue*: each site for `/world:build-site`, with what this pass fixed for it (footprint, height, what it
  must show and must not block);
- tasks for phase 1 (plan) and phase 2 (build), and a *Verdict log* for the user's decisions at the pauses.

## Step 4 — Phase 1: the plan (HALT)

1. **Data first.** Add every planned landmark, vista, overlook and sightline to `spatial.json` (`candidate`), and every
   planned site, trail and clearing to `layout.json` (keep its feature format; `decisions` for open choices). Update
   the zone planner from `layout.json` and republish it so the user can move things on the map.
2. **The terrain and forest brief:** for each target, the ground change it needs, said in the terms of the tool that
   will make it:
   - a ridge, pad or cliff in `Area1TerrainBuilder` (move a `Ridge`'s points, raise its `EndHeight` or `Crest`, narrow
     its `Reach` for a steeper face), or a new feature kind read from `layout.json` if constants no longer fit;
   - a graded line (`Area1FortRamp`'s grading, as for the fort ramp and goat track) for a path, a stair or a ledge;
   - a hand sculpt, only for shapes no rule makes (then captured);
   - a tree-free shape or sight corridor (as the tents → ruins and tents → hunter's fire corridors), sized from
     `area_views.py` (`eye … CLEAR` and the sightline `clear` field give the clearing a line needs).
   Test the brief before building: `area_views.py eye X Z EYE CLEAR` for each vista with the planned eye height and
   clearing, and say which results depend on ground that does not exist yet.
3. **The map:** `area_views.py map` into the spec's folder or the scratchpad, plus the planner.
4. **Optional concept paintings** (one per vista or key approach): only if the user wants them, from a massing
   capture repainted in Tripo Studio (<https://studio.tripo3d.ai/fr/workspace/generate-image>, Claude in Chrome) as in
   `/world:build-site` Step 4, after giving the cost.

**HALT:** give the user the brief, the map and the planner link. Record their verdict and every change in the spec's
*Verdict log*.

## Step 5 — Phase 2: terrain, forest and massing (HALT)

1. **Terrain:** make the changes in the tool or data (never by hand-painting textures or placing trees: a terrain run
   overwrites them), capture any hand sculpt first, then follow the run order (`Editor/World/CLAUDE.md` → *Run order*:
   terrain → capture → Camp Edge → Sites → ground tools where the camp ground is touched → rebake the NavMesh). Check
   the sites the run regrounds (Sites roots follow the ground; prefabs from site passes do not).
2. **Massing:** each new site, landmark and vista marker as placeholder primitives at its planned size, in the
   flat colours of `/world:build-site` Step 4, under a graybox root a tool owns (extend `Area1RemoteSites` /
   `Area1SitesBuilder` for lasting roots) or under a hand-owned root named in the site file.
3. **Checks:**
   - `python3 Tools/World/area_views.py check` (after saving: it reads the terrain asset on disk): every planned
     line passes, or the spec says why not;
   - captures from every vista at its eye height, by day and at 23:00 in Play (fog and lights only read in Play), and
     from two or three points along each main route, saved under `Assets/_Game/Art/Artworks/<area>/<Region>/views/`;
   - walk tests: each route and its time, each climb that must work, each climb that must fail
     (`CharacterController` jump-climb run, as `Climbability` requires), each drop and its landing;
   - NavMesh: NPC routes and enemy patrols in the region still reach their spots.

**HALT:** show the captures beside the brief, the `check` output, walk times and every deviation, and tell the user
how to adjust it themselves (move a ridge point or a feature in the data, rerun the tools in order; or sculpt, then
capture). Record the verdict.

## Step 6 — Review and docs

- Review through `gds-quick-dev`'s review step; patch, and log loopbacks in the spec change log.
- Docs: the spatial doc (tables, findings, priorities; statuses in `spatial.json` from `candidate` to `planned` or
  `exists`; rerun `check` and `map`, replace `spatial-map.png`); the area doc (the region's sites and exits);
  `world-index.md` if sites or NPC locations changed; the site file (`STARTING_TOWN.md`: the region's roots, heights,
  clearings, what must stay clear); `Editor/World/CLAUDE.md` (new terrain constants or feature kinds, ownership, run
  order); `deferred-work.md` for what was left.
- The **sites queue** goes into the spatial doc's *Priorities*, each entry ready for `/world:build-site <site>`.
- Spec change log: phases, verdicts, deviations, review. Set `status: done`. Offer `/perso:commit` (the data and the
  terrain asset in one commit; the docs may go in their own).
