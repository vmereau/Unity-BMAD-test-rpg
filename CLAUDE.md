# CLAUDE.md — Unity-BMAD-test-rpg

> Read this at the start of every session. It orients you to the project and records
> patterns learned during development. Coding rules live in `_bmad-output/project-context.md`.

---

## Project Identity

- **Engine:** Unity 6000.6.2f1 (Unity 6.6)
- **Render Pipeline:** URP 17.x (`Assets/Settings/PC_RPAsset`, `PC_Renderer`)
- **Input:** Unity Input System — generated class `InputSystem_Actions` at `Assets/_Game/InputSystem_Actions.cs`; legacy input disabled
- **Camera:** Cinemachine (package 6.6.0, 3.x API), third-person over-the-shoulder
- **Platform:** PC Windows x64 → Steam distribution
- **Game type:** 3D RPG

---

## Key File Locations

| What | Path |
|------|------|
| **Authoritative coding rules** | `_bmad-output/project-context.md` |
| **Art direction (all visual assets)** | `Assets/_Game/Art/ART_DIRECTION.md` |
| **GDD / architecture / narrative** | `_bmad-output/gdd.md`, `game-architecture.md`, `narrative-design.md` |
| **Area spatial design (landmarks, vistas, sightlines)** | `docs/World/Areas/area-001/spatial-design.md` + `spatial.json`; checks: `python3 Tools/World/area_views.py check` |
| **Names of people and places** (rules, cast, old name → new name) | `docs/World/naming-rules.md` — read before naming anybody; files and ids keep the old names |
| **Quest design rules** (seven, for every new quest; used by `quests:design` and `quests:audit`) | `docs/World/Quests/quest-design-rules.md` |
| **Bestiary rules** (eight, for every new creature), creature sheets, creatures and XP per area | `docs/World/Creatures/bestiary-rules.md`, `creature-index.md` |
| **Main story** (fixed events, open decisions, antagonist, mysteries, endings) and its eight rules | `docs/World/Story/story-spine.md`, `story-rules.md`: what is marked *Proposed* there is not canon |
| **Obsolete plan (history only)** | `_bmad-output/epics.md`, `implementation-artifacts/sprint-status.yaml` |
| **Ideas inbox (notes / ideas / suggestions for later)** | `docs/IDEAS.md` — see rule below |
| **Playtest notes (bugs / improvements from F8 voice notes)** | `docs/Playtest/<date>/` — written by `perso:playtest-triage` |
| **Story files + tech specs** | `_bmad-output/implementation-artifacts/*.md` |
| **Superseded proposals / archived specs** | `_bmad-output/archive/` |
| **All game source code** | `Assets/_Game/` |
| **Game assembly definition** | `Assets/_Game/Game.asmdef` |
| **Editor-only tools** | `Assets/_Game/Editor/` (`Game.Editor` asmdef). `Assets/_Game/Scripts/Editor/` compiles into the runtime `Game` assembly and requires `#if UNITY_EDITOR` |
| **Git conventions** | `.claude/rules/git-conventions.md` |
| **Path-scoped rules** | `.claude/rules/attack-pipeline.md` (auto-loads for combat / AI / animation / entity files), `tripo-studio.md` (concept docs, icons), `meshy-mcp.md` (Meshy heads / clips; its MCP is off) |
| **Generating an image** (concept art, icon, portrait) | Tripo Studio through Claude in Chrome: read `.claude/rules/tripo-studio.md` first; 3D models: Tripo MCP. Cost and the user's yes first |

> **Ideas inbox:** when the user mentions a note, idea or suggestion to keep for later ("note",
> "idée", "suggestion", "pour plus tard", "à explorer"…), add it to `docs/IDEAS.md` using its entry
> template — not to `deferred-work.md` (technical leftovers from specs) nor `docs/World/` (finished
> design). When they ask about their ideas / notes, read `docs/IDEAS.md` first.

> **Never treat `_bmad/` or `_bmad-output/` as game source code.** They are BMAD
> workflow artifacts. Always exclude them from code reviews and source analysis.

---

## Before Writing Any Game Code

1. Read `_bmad-output/project-context.md` — its rules are mandatory
2. Check the `status:` of existing specs (`spec-*.md`, older `tech-spec-*.md`) for current state
3. If a story file or tech spec exists for the task, read it fully before implementing
4. Read the folder `CLAUDE.md` for every folder you touch (index below)

---

## Development Workflow

Epics 1–4 were delivered as BMAD stories. Since mid-April 2026, work is done **only** as quick
specs in `implementation-artifacts/` via `gds-quick-dev`, which clarifies, writes the spec
(`spec-<slug>.md`), implements and reviews in one flow (`gds-quick-spec` was removed in the
2026-10-22 BMAD upgrade). `epics.md` and `sprint-status.yaml` are **obsolete** (marked 2026-09-28)
— don't update them or plan from them. Each spec's `status:` field is the source of truth: it
must be `done` in the same session the feature ships. Older `tech-spec-*.md` files use
`completed` — leave them as-is.

BMAD (core 6.12.4 + GDS 0.7.2; `_bmad/` is gitignored, only `.claude/skills/` is committed) must be
upgraded **with shims**, or GDS review steps call skills that no longer exist:
`npx bmad-method@latest install --directory . --action quick-update --modules core,gds --tools claude-code --user-name Valentin --shims -y`.
The `bmad-cis-*` skills were added by hand and are not managed by the installer.

| Skill / command | When to use |
|-----------------|-------------|
| `gds-quick-dev` | Spec and implement a feature (current default flow) |
| `gds-code-review` | Adversarial review after a feature is complete |
| `NPC:create`, `NPC:dialogue`, `NPC:teach-dialogue` | NPC data (incl. voice, talking head, skin tone) + dialogue authoring |
| `NPC:review-voice <NPC>` | Check an NPC's lines against their sheet (speech level, main trait): rewrites proposed in `docs/Dialogue/voice-review/<NPC>.md`, only the approved numbers written. Reader: `Tools/Dialogue/npc_lines.py` |
| `NPC:shop-dialogue` | Create / edit an NPC shop: topic, stock (scene `InventorySystem` via `Editor/NPCs/NpcShopEditor`), visibility conditions |
| `NPC:voice <NPC>` | Give an NPC a voice: design → an existing voice that fits, or candidates on ElevenLabs (free to listen to) → voice asset → its lines recorded with the user's credits (asks first) → link. Editor side: `VoiceCasting` |
| `quests:design` → `quests:implement` → `quests:audit` | Quest spec, Unity assets, then validation (all use the MCP `quest_report` tool) |
| `story:design [subject]` / `check` | Move the main story forward with the user, one decision at a time, and record it in `docs/World/Story/story-spine.md`, or check it against the story rules |
| `creatures:design <idea>` / `check <creature>` | Design a creature (job, question, warning, attacks, home, placement) and save its sheet in `docs/World/Creatures/`, or check an existing one against the bestiary rules; the build then goes through `gds-quick-dev` |
| `items:create <folder> [Name]` | Build a generic pickable item (`ItemSO` + world prefab + URP material + icon) from a Meshy FBX/texture folder via `Editor/Items/ItemAssetBuilder` |
| `items:icon-prompt <item>` | Build a Gothic-style icon prompt for Tripo Studio from the `Art/UI/Items` template |
| `ui:create <element\|screen> [state]` | Build prompts for implementable UI sprites (full-bleed, 9-slice, shared across screens) from the `Art/UI` sprite catalog, with `generate_image` calls and Unity import settings |
| `characters:concept-prompt <outfit>` | Build a T-pose character concept prompt (base hero + outfit) for Meshy image-to-3D, from the `Art/Characters/Humanoids` template |
| `characters:portrait-face [NPC]` | Give an NPC a portrait-matched face: front + side portrait prompts, then MediaPipe fit, projection, bake, and the **talking head** built from it, which is the one assigned (asks which NPC when none is given) |
| `characters:meshy-head [NPC]` | Give an NPC a sharper face from a Meshy 3D head of its portrait pair: generation (30 credits, asks first; needs the Meshy MCP, off since 2026-12-25), trim, landmarks, ear fit, bake onto the canonical head, then the **talking head** built from it, verified and assigned |
| `world:design-area <region> [phase]` | Design a region of the valley at area scale: brief and spatial program (landmarks, vistas, routes and loops, height layers, danger), terrain and forest brief, then terrain and massing checked from every vista (`Tools/World/area_views.py`), ending in a queue of sites for `world:build-site`; two pauses |
| `world:build-site <site> [phase]` | Take one graybox site of a designed area to final look: site survey and program, concept pack (massing captures, image-to-image prompts, build brief), user's artworks and verdict, then the build (dresser / generated prefab / tool-assembled kit) and its ground (terrain paint, grass, clutter, decals from `camp-ground.json`) with two pauses; builds are split into pieces the user can move by hand |
| `perso:playtest-triage [session]` | After a playtest recorded with **F8** in game (voice note + screenshot + context, `Scripts/Debug/CLAUDE.md`): transcribe the clips locally (faster-whisper) and file one typed markdown per remark (`bug` / `improvement` / `suggestion` / `idea` / `unclear`) in `docs/Playtest/<date>/` |
| `perso:what-next [focus]` | Read recent specs, GDD aims, `docs/IDEAS.md` and `deferred-work.md`, then recommend ranked next steps (read-only) |
| `perso:commit` | Stage, commit, and push changes |
| `perso:wrap-up` | End of session — record learned patterns in the owning folder CLAUDE.md / rule file |
| `perso:claude-md-audit` | Periodic doc maintenance — find oversized, misplaced, duplicated or stale CLAUDE.md content and restructure it (one commit per part) |

---

## During a Session — Watch for CLAUDE.md Updates

Throughout any session, actively watch for new patterns, gotchas, or rules worth preserving.
**When you spot one, immediately tell the user** before moving on. Format:

```
> [CLAUDE.md candidate] <root | Assets/_Game/... folder>
> Pattern: <one-line description>
> Suggested addition: <brief content or note>
```

Triggers to watch for:

- A Unity MCP tool behaves unexpectedly or requires a workaround
- A Unity lifecycle, serialization, or rendering edge case causes a bug or forces a code pattern
- A naming convention, namespace rule, or layer/prefab constraint is clarified or discovered
- A folder-specific CLAUDE.md is missing a rule that was applied during the session
- A code review surfaces a recurring issue not yet in the checklist
- A new system (script, prefab, SO, scene) is introduced that other agents need to know about

Put each pattern in the **most specific folder CLAUDE.md** that owns it; keep only cross-cutting
rules here. Don't duplicate a rule that already lives in `project-context.md` or a folder file.

---

## Folder CLAUDE.md Index

| Area | File (under `Assets/_Game/`) | Covers |
|------|------------------------------|--------|
| Assembly & input | `CLAUDE.md` | `Game.asmdef`, `InputSystem_Actions` dual-file contract |
| Scenes | `Scenes/CLAUDE.md` (+ `STARTING_TOWN.md`) | Boot flow, play scenarios, Core.unity managers, MCP scene-load quirk, StartingTown overview; topic file: per-site layout facts — read before placing / moving anything in StartingTown |
| Area 1 world tools | `Editor/World/CLAUDE.md` | `Tools/World/...` builders: run order, terrain capture, NavMesh bake rule, hand edits, palisade log walls, broken stretch, grading, root ownership, play tests |
| Core | `Scripts/Core/CLAUDE.md` | `CursorManager`, `GameLog`, `GameConstants`, `WorldStateManager` / world facts, theft / gold request payloads |
| Save / Time | `Scripts/Core/Save/CLAUDE.md`, `Scripts/Core/Time/CLAUDE.md` | `SaveSystem` / save files / restore rules; `GameClock`, `GameTime`, `DayNightController` |
| Animation drivers | `Scripts/Core/Animations/CLAUDE.md` | `AIAnimationDriver` polymorphism (Brain/Health → Driver → Bridge) |
| AI | `Scripts/AI/CLAUDE.md` (+ `PERCEPTION.md`, `COMBAT.md`, `RANGED_EQUIPMENT.md`, `KNOCKOUT.md`, `RELATIONS.md`) | Entity brains, health, factions, entity presence / loot, rules; topic files: perception / witness / theft / trespass, melee / tactics / blocking / potions / stance, ranged / NPC equipment, knockout / execute / looting / murder fight, relationship / mutual defense / area law |
| NPC AI | `Scripts/AI/NPC/CLAUDE.md` | NPC routines, sleep and activities (work / sit / talk), `NPCPresence` dialogue (forced topics, talk openers, close), toll gates, StartingTown routine cast |
| Combat | `Scripts/Combat/CLAUDE.md` (+ `PLAYER_COMBO.md`, `BOW.md`, `EXECUTE.md`) | `WeaponHitbox`, hit resolution, hitbox binding, draw/sheathe; topic files: player combo, bow aim/arrows, execute stomp |
| Player | `Scripts/Player/CLAUDE.md` (+ `PLAYER_STATES.md`, `CAMERA.md`) | `PlayerStateManager` gates, `IsAirborne`, animation driver, lock-on; topic files: seated / climbing / sneak / swim / stamina / stance / unconscious, Cinemachine OTS camera |
| Progression | `Scripts/Player/Progression/CLAUDE.md` | XP / level / LP / skills event chain |
| Factions | `Scripts/Factions/CLAUDE.md` | Player faction standing core: `PlayerFactionState` (standings, memberships, ranks, save), `AreaLaw` (an area's law faction), `FactionCatalogSO` pair relations, fact-driven switches, ranks / lore data, all-or-nothing faction act lists (dialogue choices, rewards), join-chain closing |
| Inventory | `Scripts/Inventory/CLAUDE.md` | Inventory, equipment, action bar, pickups |
| World | `Scripts/World/CLAUDE.md` (+ `INTERACTION.md`, `DIALOGUE_SYSTEM.md`, `FACT_OBJECTS.md`) | Interaction, dialogue, containers, doors/locks, `PersistentID` / `SaveableObject`; topic files: interaction / theft / trespass / doors / beds, dialogue flow, fact- and clock-driven world objects |
| Ladders | `Scripts/World/Ladders/CLAUDE.md` | Climbable ladders for the player and NPCs: adding one, NavMesh area `Ladder`, `Ladder.ChasePoint`, giving way, falls |
| Arena | `Scripts/World/Arena/CLAUDE.md` | `ArenaMatch` (sign-up → challenge → solo fist fight → end, saved and resumed through the fight record), `ArenaRules`, `ArenaFightSO` rungs, `BareHandedFact`, the crowd (`ArenaCrowd`: spectators, lines, crowd clips) |
| Crowds | `Scripts/World/Crowd/CLAUDE.md` | `CrowdGathering` (shared spectator core: take, watch clips, reactions, release), `CrowdRules`, `CrowdSO`, `BrawlCrowd` (any player brawl: free NPCs ring the fight and comment; `Spectators` for witnesses) |
| Story sequences | `Scripts/World/Story/CLAUDE.md` | `ArrivalSequence` (event-001); story sequences may drive components directly |
| Crafting | `Scripts/Crafting/CLAUDE.md` | `RecipeSO`, `CookingStation` → `CookingSystem`, `CookingRules`, smithing |
| Crafting UI | `Scripts/UI/Crafting/CLAUDE.md` | `CookingUI` (cooking / smithing screen), recipe card, craft count |
| Status effects | `Scripts/StatusEffects/CLAUDE.md` | `StatusEffectSO` / catalog, clock-driven `StatusEffectHost` (food heal over time), payout math |
| Audio | `Scripts/Audio/CLAUDE.md` | `MusicPlayer`, `SfxPlayer` (pooled one-shots via `OnSfxRequested`), NPC voices (`NpcVoicePlayer`: line + voice → clip, subtitles, group reactions), `SoundCueSO`, `MainMixer` + volume settings, footsteps |
| Sound clips | `Art/Sounds/CLAUDE.md` (+ `voices/VOICES.md`) | SFX naming / import recipe, cue assets, ElevenLabs prompt table, NPC voice recording workflow (`Tools/Audio/NPC Voices`); generated list: which ElevenLabs voice each NPC voice comes from |
| Stealth | `Scripts/Stealth/CLAUDE.md` | `IStealthTarget`, `StealthDetection` formula, `StealthConfigSO`, detection gizmos + F3 overlay |
| Rendering | `Scripts/Rendering/CLAUDE.md` | `InteractionOutlineFeature` (URP RenderGraph), `Outline` rendering layer, outline shaders |
| Dev tools | `Scripts/Debug/CLAUDE.md` | `Game.DevTools` namespace rule, respawn scaffolding |
| UI | `Scripts/UI/CLAUDE.md` (+ `Crafting/`, `Dialogue/`, `HUD/`, `Inventory/` (+ `CONTAINER_TRADE.md`), `Quest/`, `Screens/`, `Skills/`, `Factions/`, `Glossary/`, `Map/`) | Canvas, cursor, UI input lifecycle, `IScreenPanel` contract, drag ghosts; HUD (incl. toasts), screens (incl. gated tabs `ITabGate`), dialogue, inventory / container / trade, quest UI, skills tab, factions tab, glossary tab (people / places, met / found facts, Refresh Glossary), map tab (owned maps, parchment art script, zoom / drag / Home) |
| Prefabs | `Prefabs/CLAUDE.md` | Layer rules + index of the prefab-family files below |
| Player prefab | `Prefabs/Player/CLAUDE.md` | Player hierarchy, camera/audio ownership, sockets, hurtbox |
| UI prefabs | `Prefabs/UI/CLAUDE.md` | `UICanvas` hierarchy, EventSystem placement, nested-panel wiring |
| Entity prefabs | `Prefabs/Entities/CLAUDE.md` | `Entity_base`, `NPC_base Variant`, variant-editing gotchas |
| Monster prefabs | `Prefabs/Entities/Monsters/CLAUDE.md` | Monster hierarchy, hit-detection physics |
| Hut prefabs | `Prefabs/World/Huts/CLAUDE.md` | Generated worker hut prefabs: the five camp districts' own huts (30 plots, one common wood, each district's way of building and state of repair, build and place commands), the board-built shell and its contract, graybox rollout tool, home yard dressing tool |
| Warehouse prefab | `Prefabs/World/Warehouse/CLAUDE.md` | Generated Area 1 warehouse (script-built Blender model, ground capture, parts file), its contract (walk boxes, `Ramp_Camp`, rubble colliders, lanterns), its cellar (a room under a terrain hole, dock door, shut hatch), its quay (deck, barge, tally room, retaining wall, cellar side room) and known limits |
| Dock gate prefab | `Prefabs/World/DockGate/CLAUDE.md` | Generated Area 1 dock gate (palisade gateway, open leaves, guard lean-to, fire basket at night), its pipeline, contract and known limits |
| Camp gates prefabs | `Prefabs/World/CampGates/CLAUDE.md` | The six other generated Area 1 gates (arrival towers, compound, fort, fields, quarry toll gate, wood gate) in movable pieces: pipeline with the ground capture, seating by Camp Edge / Sites, moving pieces by hand, known limits |
| Camp square prefab | `Prefabs/World/CampSquare/CLAUDE.md` | Generated Area 1 camp square (stage, Company flags, inner gate with a guard's corner, split-log wall and goods towards the East Court) in movable pieces: pipeline, contract, the place command (what it removes, what Sites leaves out) and known limits |
| Company yard prefab | `Prefabs/World/CompanyYard/CLAUDE.md` | Generated Area 1 Company yard (muster board, well, tailor's house, convoy shed with its wagon, kit rocks at the fort's foot) in movable pieces: pipeline, contract, anchors for later NPCs, moving pieces by hand and known limits |
| Gang house prefab | `Prefabs/World/GangHouse/CLAUDE.md` | Generated Area 1 gang house (lodge on a rubble base, deck, pier, walkway, the basement behind a hidden door under a terrain hole, the shored smuggling tunnel to the warehouse cellar), the wilderness gate beside it, their pipeline and contract, the command that readies the site, and known limits |
| Cookhouse prefab | `Prefabs/World/Cookhouse/CLAUDE.md` | Generated Area 1 canteen (cookhouse with kitchen and restricted store, porch, mess shelter, tables, alley fence), its contract, and the command that places it with its dressing, the moved NPCs and the store's restricted area |
| Fishery prefab | `Prefabs/World/Fishery/CLAUDE.md` | Generated Area 1 Company fishery (smokehouse, cart shed, racks, skiffs) and the pier joined to the warehouse quay, in movable pieces: pipeline, contract, the place command (waypoints, pier restricted area) and known limits |
| Wretches' Shelves prefab | `Prefabs/World/WretchesShelves/CLAUDE.md` | Generated Area 1 Wretches' Shelves (plank deck on the bank, rooms built into the rock, alcoves, burrow, enterable hovels, perch, log stair, plank ramp) in movable pieces: pipeline, the terrain holes and the bake, walk rules, known limits |
| Stoneworks prefab | `Prefabs/World/Stoneworks/CLAUDE.md` | Generated Area 1 Stoneworks yard (masons' lodge and cutting bay, stone yard and saw, sharpening lean-to, loading bank and derrick, masons' row and fire, weighing beam, tally post, ox pen) in movable pieces: pipeline, contract, moving pieces by hand and known limits |
| Forge and store prefab | `Prefabs/World/ForgeStore/CLAUDE.md` | Generated Area 1 forge and Company store (workshop, Rainer's room, cart passage with a loft, shop, back room, ox stall) in movable pieces: pipeline, the place command (both men, beds, chests, anvil, restricted areas), moving pieces by hand and known limits |
| Timber yard prefab | `Prefabs/World/TimberYard/CLAUDE.md` | Generated Area 1 timber yard and sick house (saw stage and skids, carpenters' shop, drying shed, sick house, dead-house, yard pieces) in movable pieces: pipeline, the place command (two sawyers, seat, restricted areas), moving pieces by hand and known limits |
| Farm prefabs | `Prefabs/World/Farm/CLAUDE.md` | The four generated Area 1 farm prefabs (tithe barn with cart doors on the clock and a barred hatch, working yard, manager's house and garden, fields in harvest) in movable pieces: pipeline, the place command, moving pieces by hand and known limits |
| Hunting camp prefab | `Prefabs/World/HuntingCamp/CLAUDE.md` | Generated Area 1 Company hunting camp (log lodge, fire, meat pole, skinning and arrow benches, hide frames, smoking rack) in movable pieces: pipeline, the place command (beds, log seats, the lead hunter's day), moving pieces by hand and known limits |
| Garrison prefab | `Prefabs/World/Garrison/CLAUDE.md` | Generated Area 1 garrison (gate tower, barracks with armoury, staff house, log walls, yard pieces) in movable pieces: pipeline, the place command (beds, chests, spots, restricted areas), moving pieces by hand and known limits |
| Short Measure prefab | `Prefabs/World/ShortMeasure/CLAUDE.md` | Generated Area 1 tavern (two joined two-storey houses: common room with a gallery, guards' corner, kitchen, guest rooms, a cellar in a terrain hole) in movable pieces: pipeline, the place command (hole, doors, restricted areas), moving pieces by hand and known limits |
| Fight pit prefab | `Prefabs/World/FightPit/CLAUDE.md` | Generated Area 1 fight pit (timber and rubble lining, gateway, fire baskets, fighters' lean-to, betting table, crowd's fire, washing place, lookout) in movable pieces: pipeline with the dig, contract, moving pieces by hand and known limits |
| East court prefab | `Prefabs/World/EastCourt/CLAUDE.md` | Generated Area 1 east court (bunkhouse, twin hut, long hut, sleeping shed, yard fire, gateway, hidden passage) in movable pieces: pipeline, the place command (real beds and door, removed huts, opened wall) and known limits |
| Groundworks prefab | `Prefabs/World/Groundworks/CLAUDE.md` | Timber and stone on the camp districts' ground shapes (the East Court's sunk square, the Warren's deck and stair, the Wretches' planks, the arrival tower's boardwalk) in movable pieces: the relief file and dig tool, pipeline, rules for a dug edge |
| Gang corner prefab | `Prefabs/World/GangCorner/CLAUDE.md` | Generated Area 1 gang corner (smoke den under the boss's porch, the boss's cellar in a terrain hole, reached from the den only, long room, Ketch's room, twin hut, market front, canvas corners, gang fire with seat prefabs) in movable pieces: pipeline, the place command and what it refuses, moving pieces by hand and known limits |
| Warren prefab | `Prefabs/World/Warren/CLAUDE.md` | Generated Area 1 Warren (gallery with huts along the west bank, lookout, loft house, stilt hut, bridges, den, sleeping shed, court fire) in movable pieces: pipeline, the place command, moving pieces by hand and known limits |
| Fort walls prefab | `Prefabs/World/FortWalls/CLAUDE.md` | Generated Area 1 fort walls (stone curtain wall with a wall-walk, keep, three low towers, cart gatehouse, postern bridge, two stairs, a breach) in movable pieces, the keep's inside (floors, ladders, doors) and the dungeon under it with its guarded archway, the west bank's rock face: pipeline, seating by Sites and the skipped hill palisade, the place command, contract and known limits |
| Fort dungeon prefab | `Prefabs/World/FortDungeon/CLAUDE.md` | Generated Area 1 fort dungeon under the bailey (gallery, lock-ups, willing men's hall, shelter stair; deep cells, workroom, study, waking room, lime room) in movable pieces: pipeline, the place command (hole, dry pocket, areas, looks, spots), locks and keys, light, moving pieces by hand and known limits |
| Fort side entrance prefab | `Prefabs/World/FortSideEntrance/CLAUDE.md` | Generated Area 1 fort side entrance (cliff clad in kit rocks, treadwheel crane and stage, wall hoist, dressed foot path, sentry corner, drop zone) in movable pieces: pipeline, the rock plan, contract, moving pieces by hand and known limits |
| Mountain pass prefab | `Prefabs/World/MountainPass/CLAUDE.md` | Generated structures of the pass west of Area 1 (stone bridge and gate, rock arch and broken ledge, road walls): pipeline, contract, known limits. The ground, the mountains, the night camp, the wildlife and their run order: `Editor/World/CLAUDE.md` → Mountain pass; their look: `Art/Environment/Pass/NORDIC_MOUNTAINS_CONCEPTS.md` |
| Pass ruins prefab | `Prefabs/World/PassRuins/CLAUDE.md` | Generated ruins across the pass's gorge (ancient front in the cliff, three old beeches whose roots hold it, five plain rooms, the cliff round them): pipeline, contract for the later interior, what keeps the player from climbing out, moving pieces by hand and known limits |
| Item prefabs | `Prefabs/Items/CLAUDE.md` | World-item (drop / pickup) requirements |
| Weapon prefabs | `Prefabs/Items/Weapons/CLAUDE.md` (+ `WEAPON_TOOLS.md`) | `_World` / `_Visual` convention, sockets, grip; topic file: Weapon Creator / Pose Tuner |
| Items data | `ScriptableObjects/Items/CLAUDE.md` (+ `ADDING_ITEM_TYPES.md`) | `ItemSO` family, fields, `Resolved*` rules; topic file: adding an item type |
| Art direction | `Art/ART_DIRECTION.md` | Shared palette, materials vocabulary, banned prompt words, per-asset-type direction — read before any art prompt |
| Environment / ruins | `Art/Environment/CLAUDE.md` (+ `ANCIENT_CIVILIZATION.md`, `RUINS_LOOK_TEST.md`) | Ancient-civilization direction (open; v1 archived; pack placeholders allowed), ruins prompt templates (v1); topic file: look-test batch + verdict log |
| Camp kit | `Art/Environment/Camp/CLAUDE.md` (+ `WAREHOUSE_CONCEPTS.md`, `PALISADE_CONCEPTS.md`, `BROKEN_STRETCH_CONCEPTS.md`, `GANG_HOUSE_CONCEPTS.md`) | Worker camp kit rules (wall modules, roofs, scale, kit lights, custom Blender pieces, one wood for the camp, round logs); topic files: warehouse, palisade and broken-stretch reference captures, artwork prompts and build briefs |
| Interior kit | `Art/Environment/Interior/CLAUDE.md` | Interior textures and `M_Int_*` materials, kit furniture, beds, stations, chests and meal things: pipeline, the material swap of a building, pack props to use with it |
| UI art | `Art/UI/CLAUDE.md` (+ `UI_METRICS.md`) | UI sprite catalog + prompt template, sprite import recipe, `UILayoutCapture` (measure / preview); topic file: UI metrics, screen catalog |
| Inventory filter glyphs | `Art/UI/Inventory/CLAUDE.md` | Filter-glyph icon prompt and import settings |
| Origin illustrations | `Art/UI/Origins/CLAUDE.md` | Origin pick artwork: illustration prompt template + per-origin scenes, import, `OriginSO._artwork` |
| Item icons | `Art/UI/Items/CLAUDE.md` | Icon naming/import, Gothic-style AI prompt template, `generate_image` (Gemini via OpenRouter) |
| NPC data | `Data/NPCs/CLAUDE.md` (+ per-NPC folders) | NPC data SOs, memories, dialogue |
| Quest / skill data | `Data/Quests/CLAUDE.md`, `Data/Skills/CLAUDE.md` | Quest and skill assets |
| Facts | `Data/Facts/CLAUDE.md` | Fact types, keys, who sets / reads them, naming |
| Quest Explorer | `Editor/QuestExplorer/CLAUDE.md` | `Tools/Quests/Quest Explorer`: reference index, validator, editing; `QuestReport` + MCP `quest_report` for Claude |
| Character models | `Art/Characters/Humanoids/CLAUDE.md` (+ `PIPELINE.md`, `HEADS_SKIN.md`) | Character concept + face portrait prompt templates, talking gesture clips (Mixamo download, trim, fixes), turn-in-place clips; topic files: Meshy → Mixamo → Unity pipeline, body swap, head/body split; NPC heads (NPCs wear talking heads; portrait and Meshy heads are their sources), skin tones |
| Combat animations | `Art/Characters/Humanoids/Animations/Combat/CLAUDE.md` (+ `BAKE_RECIPES.md`, `MESHY_PROMPTS.md`) | Attack clip events, per-clip hit/combo timings; topic file: Blender / `.anim` bake recipes |
| Humanoid controller | `Art/Characters/Humanoids/Controllers/CLAUDE.md` | `Humanoid_Template` layers/params, SMB wiring, combo transition rules |

---

## Unity MCP Tool Quirks

- **Project custom MCP tools** live in `Assets/_Game/Editor/Mcp/` (`Game.Editor.Mcp`, compiled only with the MCP package): `quest_report`.
- **`execute_code`**: `Object` is ambiguous (System vs UnityEngine) — write `UnityEngine.Object`. Its `replay` action
  with `index` 0 is not the last call (it restarted a NavMesh bake): send the code again with `execute`. A call that
  fails with no message usually threw: wrap the body in `try` / `catch` and return the exception. It refuses `AssetDatabase.DeleteAsset`
  (blocked pattern): delete your own files with `rm` (asset + `.meta`), then `AssetDatabase.Refresh()`.
- **A `git checkout` of a `.meta` does not reset the importer Unity holds in memory** (a model kept `avatarSetup` Copy From Other
  after the revert): set the fields back through the importer (`ModelImporter`) and `SaveAndReimport`.
- **`manage_asset(action="move")`** is unreliable — partial moves have been observed. Fallback: `Bash mv` (move the `.meta` too) + `refresh_unity(mode="force")`.
- **`manage_gameobject(create)` ignores `component_properties` for Canvas `renderMode`** — Canvas always defaults to `renderMode = 2` (World Space). After creating a Canvas GO, always follow up with `manage_components set_property renderMode 0` to set Screen Space Overlay.
- **`refresh_unity(mode="force")` after direct YAML edits destroys the edits** — Unity reimports from cached in-memory state, discarding disk changes. After YAML-editing a `.prefab` file directly, always use `refresh_unity(mode="if_dirty")`. Never use `force` after a raw YAML edit.
- **`run_tests` (EditMode) saves the open scene and leaves an empty untitled one open**: reopen the scene before any scene work
  (`EditorSceneManager.OpenScene`). A compile error in the test assembly does not fail the run: it uses the last
  assembly that compiled, so new tests are silently absent. Read the console for `error CS` before trusting a pass. A
  compile error anywhere also keeps `manage_editor(play)` from entering Play while it answers "Entered play mode".
- A test run can also save `Core.unity` with font-override noise: check `git status` afterwards and restore it.
- **Anything changed in Play is lost when Play stops**: a routine spot, seat or bed approach moved (or created) through
  `execute_code` / `manage_gameobject` while playing comes back at its old place. Test the move in Play, then redo it
  in edit mode and save the scene.
- The scene-loading quirk (`manage_scene(load)` can't reach sub-folder scenes) lives in `Scenes/CLAUDE.md`.

---

## Unity Lifecycle Gotcha: OnDisable Before OnEnable

Unity's first-activation order is `Awake → OnEnable → Start`.
If `Awake()` sets `enabled = false`, Unity calls `OnDisable()` **before** `OnEnable()` has run.
Any field initialized in `OnEnable()` (e.g. `_input`) will be `null` in `OnDisable()`.

**Required pattern whenever `_input` is initialized in `OnEnable()`:**

```csharp
private void OnDisable()
{
    if (_input == null) return; // Guard: Awake may disable before OnEnable runs
    _input.UI.Disable();
    _input.Player.Disable();
    _input.Dispose();
}
```

---

## Code Review Checklist (Patterns Found in Practice)

Cross-cutting issues to check in every Unity MonoBehaviour review. Folder-specific checklists
(namespace, cursor, logging, prefab/layer, input, animator) live in the folder CLAUDE.md files
and `project-context.md` — apply those too.

| Severity | Pattern |
|----------|---------|
| HIGH | `OnDisable` uses fields initialized in `OnEnable` without a null guard (see lifecycle gotcha above) |
| HIGH | Editor script under `Scripts/Editor/` without `#if UNITY_EDITOR` — breaks player builds |
| MEDIUM | Public method on MonoBehaviour dereferences a `[SerializeField]` dependency without a null guard — `Awake` setting `enabled = false` does NOT block external callers from reaching public methods; add `if (_dep == null) return;` at the top of every public method that uses a serialized dependency |
| MEDIUM | Spec changes a player-visible string or behavior (prompt, label, format) but EditMode tests still assert the old value — grep `Assets/Tests/` for the old value in the same session |
| MEDIUM | `GetComponent<T>() ?? AddComponent<T>()` (or `?.` on a Unity object) — a missing component is a Unity fake null, not C# null, so `??` never adds it; use `TryGetComponent(out T c) ? c : AddComponent<T>()` |
| MEDIUM | `.meta` file manually created and missing `MonoImporter` block — Unity may regenerate with new GUID on reimport, breaking prefab script references |
| LOW | `private const string TAG` declared in a class that has no `GameLog.*` calls — dead code, remove it |
| LOW | `[SerializeField]` field declared but never read or written in code — remove unless a future story explicitly needs it |
| LOW | `System.Enum.GetValues(typeof(T))` inside a button-click or event handler — allocates a new array on every call; cache as `static readonly T[]` at class level |
| LOW | `Transform.Find("ChildName")` with no warn/error when null — fails silently if a prefab child is renamed; log a warning when the result is null and the feature is expected |
| LOW | Story/spec File List missing Unity-generated assets — FBX, AnimatorController, `.meta` files, and `Assets/*.lighting` (auto-created when any scene's lighting settings change) |
