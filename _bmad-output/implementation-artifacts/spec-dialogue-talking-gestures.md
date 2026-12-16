---
title: 'Dialogue gestures: the speaking NPC moves its body to fit the line'
type: 'feature'
created: '2026-12-16'
status: 'done'
baseline_commit: '4f274aa97c791273d3c5590b0c74bdb9afea3f41'
context:
  - '{project-root}/Assets/_Game/Scripts/Core/Animations/CLAUDE.md'
  - '{project-root}/Assets/_Game/Art/Characters/Humanoids/Controllers/CLAUDE.md'
  - '{project-root}/Assets/_Game/Scripts/World/DIALOGUE_SYSTEM.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A talking NPC stands in its idle whatever it says, so a threat, a plea and a joke look the same.

**Approach:** Each dialogue line has a mood. When the line starts, the speaking NPC plays one upper-body Mixamo gesture for that mood, then settles back to idle.

## Boundaries & Constraints

**Always:**
- Moods: Neutral (default), Explain, Angry, Afraid, Refuse, Sad, Warm. One field on `DialogueNode`; existing nodes need no edit.
- Delivery drives only the voice, mood only the body. A Neutral line with a Shout or Threat delivery gestures as Angry.
- Upper body only. The torch arm and hand layers stay on top. The Base layer always wins when it plays a full-body state.
- Gestures read polled state ("which line is on screen"), written only by `DialogueSystem`. When that state clears, the gesture is released, whatever the cause.
- Gesture length never depends on a voice clip.

**Ask First:**
- **Pilot gate:** after `explain two hands` plays in game, HALT and show it. Import and tune the other 18 clips only after Valentin's OK.
- Replacing or dropping a listed clip; changing a mood on a line outside the first set.

**Never:** facial animation, lip sync, player gestures, camera changes, turn-in-place clips (own spec later), Meshy motion, hand edits of the tool-built controller layers.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Line starts | Mood with clips | One gesture blends in, plays once, blends to idle; never the same variant twice in a row | Mood without clips: Neutral; none: idle |
| Quick skip | New line, same mood, gesture running | Running gesture continues | N/A |
| Mood change | New line, other mood | Crossfade to the new gesture | N/A |
| Nobody speaks | Topic list, empty choice text, trade window | Gesture released, idle | N/A |
| Interruption | Hit, knockout, fight, unload, close request | Released at once; nothing left on the NPC | Destroyed speaker: no error |
| Still turning, waking or sheathing | Line starts | Gesture waits; dropped if the line ends first | Large turn: starts after at most ~0.5 s |
| Seated or other full-body state | Line starts | No gesture | N/A |
| Torch or shield held | Line starts | Item stays held; the free arm and torso gesture | N/A |
| Counter or wall in front | Obstacle within the clip's reach | Only compact gestures are picked | None compact: idle |
| Bark outside dialogue, player, monster | Any | No gesture | N/A |

</frozen-after-approval>

## Code Map

- `Assets/_Game/ScriptableObjects/Dialogue/DialogueNode.cs`, `SpokenLine.cs`, `BarkDelivery.cs` -- line data; `Spoken` builds the line, `_openingLine` (barks) replaces it
- `Assets/_Game/Scripts/Core/DialogueStage.cs` -- static polled state; gains the current line
- `Assets/_Game/Scripts/World/DialogueSystem.cs` -- `SpeakLine` (3 callers: forced line, `AdvanceToNode`, brush-off) returns early when unvoiced; `CutLineVoice` marks a line's end
- `Assets/_Game/Scripts/AI/EntityBrain.cs` -- `IsSpeakerInDialogue`, `TickConversation`, `FaceConversationPartner`
- `Assets/_Game/Scripts/Core/Animations/` -- `AIAnimationDriver` → `HumanoidAIAnimationDriver` → `HumanoidAnimationBridge`; `UpperBodyWeight`, `OffhandArmRule`
- `Assets/_Game/Editor/Characters/OffhandArmLayerBuilder.cs` -- pattern for an idempotent controller builder
- `Assets/_Game/Art/Characters/Humanoids/Animations/Gestures/` -- clips (19, plus 2 corrected copies in `Fixed/`)

## Tasks & Acceptance

**Execution:**
- [x] `ScriptableObjects/Dialogue/DialogueMood.cs`, `DialogueNode.cs`, `SpokenLine.cs` -- add the enum (explicit ints), the field, and the mood on the spoken line
- [x] `Scripts/Core/DialogueStage.cs`, `Scripts/World/DialogueSystem.cs` -- publish line serial + resolved mood for voiced and unvoiced lines; clear on list, empty text, trade, close
- [x] `Scripts/Core/Animations/DialogueGestureRules.cs` -- pure rules: mood from delivery, variant pick, start / keep / crossfade / release -- testable
- [x] `ScriptableObjects/Dialogue/DialogueGestureSetSO.cs` + asset -- mood → clips, with the measured forward reach, overall and below counter height
- [x] `Editor/Characters/DialogueGestureBuilder.cs` -- build UpperBody states tagged `Gesture` and the import settings (Copy From Other avatar, `Idle.fbx`)
- [x] `UpperBodyWeight.cs`, `HumanoidAnimationBridge.cs`, `AIAnimationDriver.cs`, `HumanoidAIAnimationDriver.cs`, `EntityBrain.cs` -- play and release through the existing path; monsters do nothing
- [x] **PILOT GATE** -- show clip 1 on one NPC in StartingTown, HALT
- [x] Other 18 clips -- import, trim the long ones (`angry arguing` 20.8 s, `explain conversation` 10.3 s), measure reach, tune blends
- [x] `Data/NPCs/` -- moods on 32 lines: Edwy 7, Harl 8, Bren 8, Tob 6, Voss arrival 3
- [x] `Assets/Tests/EditMode/` -- matrix cases for the rules, stage line state, `UpperBodyWeight`; controller test finds every gesture state, layer indices unchanged
- [x] Docs (`DIALOGUE_SYSTEM.md`, Animations / Controllers / Humanoids `CLAUDE.md`), `deferred-work.md` -- record the system; close the entry, keep turn-in-place open

**Acceptance Criteria:**
- Given any existing node with no mood set, when its line starts, then the NPC gestures as Neutral (or Angry by delivery) and no asset was edited for it
- Given ten lines skipped as fast as input allows, when watching the NPC, then no gesture restarts or snaps
- Given the guard-armour and work-clothes outfits, when each of the seven moods plays, then a capture shows no arm through body, shield or counter
- Given the arrival speech and Harl's toll, when the NPC opens the talk itself, then gestures play as in a player-started talk

## Design Notes

The gesture needs its own tag: `UpperBodyAction` would release the torch arm. `UpperBodyWeight.Target` returns 1 for `Gesture` unless the base is full-body. Hand layers replace fingers, so pointing reads as a relaxed hand.

One gesture per line, even a long one: repeating would look like a loop.

## Verification

**Commands:**
- `run_tests` (EditMode) -- expected: all pass, console free of `error CS`

**Manual checks:**
- StartingTown play mode: captures per mood on both outfits, torch at night, Tob's counter, every interruption row

## Verification Results (2026-12-16)

- Every mood captured in game on Bren (work clothes) and Harl (armour, shield on the back); Edwy at night with the torch up.
- `sad rejected` and `warm thankful` corrected by the builder (bent double; hand inside the chest).
- Released within a few frames, nothing left on the NPC: player or NPC hit, knockout, fight, close, region unload, trade window, topic list.
- Tob at his counter: fingers stay 9 cm or more from it, also when he starts turned away. Only `warm thankful` fits there, so a
  second Warm line in a row plays the idle (no repeat).
- Not tested: a seated NPC (the game has no seated state yet).
- The three review passes led to patches only: own-arm hits and direction of the probe, lines that arrive as a gesture ends,
  turn wait spent by other waits, repeat rule, builder guards, docs.

## Suggested Review Order

**One line, one gesture**

- Entry point: polls the line on screen and decides every frame
  [`DialogueGesturePlayer.cs:40`](../../Assets/_Game/Scripts/Core/Animations/DialogueGesturePlayer.cs#L40)

- The whole decision, pure: keep, start, wait or release
  [`DialogueGestureRules.cs:33`](../../Assets/_Game/Scripts/Core/Animations/DialogueGestureRules.cs#L33)

- Line state: polled, no events, a serial per line
  [`DialogueStage.cs:40`](../../Assets/_Game/Scripts/Core/DialogueStage.cs#L40)

- Voiced and unvoiced lines both publish here
  [`DialogueSystem.cs:309`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L309)

**Mood**

- Seven moods; a Neutral shout or threat counts as Angry
  [`DialogueMood.cs:23`](../../Assets/_Game/ScriptableObjects/Dialogue/DialogueMood.cs#L23)

- The one new field authors fill in
  [`DialogueNode.cs:24`](../../Assets/_Game/ScriptableObjects/Dialogue/DialogueNode.cs#L24)

**Hands stay out of things**

- Two bands probed toward the player, own ragdoll skipped
  [`DialogueGesturePlayer.cs:129`](../../Assets/_Game/Scripts/Core/Animations/DialogueGesturePlayer.cs#L129)

- Never the same twice in a row, never one that does not fit
  [`DialogueGestureSetSO.cs:76`](../../Assets/_Game/ScriptableObjects/Dialogue/DialogueGestureSetSO.cs#L76)

**Interruption**

- A passive NPC that is hit keeps talking, so the hit stops the gesture
  [`DialogueGesturePlayer.cs:92`](../../Assets/_Game/Scripts/Core/Animations/DialogueGesturePlayer.cs#L92)

- Own tag: the torch arm stays up, full-body states win
  [`UpperBodyWeight.cs:21`](../../Assets/_Game/Scripts/Core/Animations/UpperBodyWeight.cs#L21)

**Assets and peripherals**

- Builds import settings, states, measured reaches; corrects two clips
  [`DialogueGestureBuilder.cs:62`](../../Assets/_Game/Editor/Characters/DialogueGestureBuilder.cs#L62)

- Brain pushes who speaks and the way to the player
  [`EntityBrain.cs:1444`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1444)

- Rules, pick, line state and built controller states
  [`DialogueGestureTests.cs:13`](../../Assets/Tests/EditMode/DialogueGestureTests.cs#L13)
