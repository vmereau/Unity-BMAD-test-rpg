# DialogueSystem — flow, forced lines, choices, close requests

> Read when touching `DialogueSystem`, `ChoiceItemRules`, or anything that opens / closes NPC dialogue
> (forced lines / topics, choice items and gold, give-item, close requests, trade window interplay).

---

## Flow

Drives NPC dialogue flow (start nodes, choices) using the NPC's memory/graph components.

- Requests arriving while a dialogue is open are **ignored** (warning).
- Closes on `OnPlayerKnockedOut` and `OnPlayerDied`, and when the conversation is interrupted (→ Staging).
- `NotifyTopicCompleted` is silent for topics without a `dialogueFact`.

---

## Staging (spec-dialogue-staging-camera-and-facing)

- **`DialogueStage`** (`Scripts/Core/DialogueStage.cs`, static): the speaker (`EntityBrain.SpeechSource`), `IsStaged`, the
  `DialogueStagingConfigSO`. **Written only by `DialogueSystem`, polled every frame** by `DialogueCamera`, `CameraController`,
  `PlayerController` and the speaker's `EntityBrain`. Never add a started / ended event for it: a missed end is how a camera or
  an NPC gets stuck. A destroyed speaker reads as not staged.
- Staged = dialogue open, or the trade window opened from it still open (`DialogueStageRules.ShouldStage`).
- **Interrupted** (`DialogueStageRules.IsInterrupted`, checked in `Update`) → `Close()`, or the trade window closes: the player
  took damage (`PlayerHealth.DamageRevision`), or the speaker is destroyed, inactive, down or `IsInCombat`. A speaker hit
  without entering combat (passive NPC) keeps talking. **Player hit** during a toll or a theft return = refusal, like Escape. **Speaker drawn into a fight**:
  the toll aborts (collector disturbed) and a theft return ends unanswered (no refusal brawl; the thief keeps the goods).
- **The speaker steps round to the player** (spec-dialogue-turn-in-place): under 10° off it stays as it stands. A
  toll or a scold, and the way back to its spot facing, step the same way.
  Details: `Scripts/Core/Animations/CLAUDE.md` → Turn in place.
- Every new way to open a dialogue goes through `EnterDialogue(speaker)`: set `NPCDialogueRequestData.speaker`, or the
  conversation has no staging.

### Line mood and gestures (spec-dialogue-talking-gestures)

- **`DialogueNode._mood`** (`DialogueMood`: Neutral default, Explain, Angry, Afraid, Refuse, Sad, Warm) = what the body shows;
  **`_delivery`** = how the voice sounds. Two fields because they differ ("whispered, afraid"), but never fill both for the same
  thing: a Neutral line delivered as Shout / Threat already plays as Angry (`DialogueMoodRules.Resolve`). The later
  facial animation reads the same mood.
- **The line on screen** is part of the polled state: `DialogueStage.HasLine`, `LineMood`, `LineSerial` (+1 per line). Set by
  `DialogueSystem.SpeakLine` for voiced and unvoiced lines alike; cleared by the topic list, an empty choice text, the trade
  window and the close. `IsStaged` alone doesn't mean somebody is talking.
- Who plays them: `DialogueGesturePlayer` (`Scripts/Core/Animations/CLAUDE.md`). Lines without a mood nod or make a small
  hand gesture; only the lines that carry a feeling need one.

---

## Forced lines and topics (NPC-initiated)

- **Voice:** `forcedLine`, brush-offs and nodes with `_voiced` ticked are also raised on `OnSpeechRequested` (`dialogue = true`)
  with the request's `npcEntity` and `speaker`: set both on any new request. Advancing or closing cuts the line
  (`OnSpeechCut`). Daily-ration lines are unvoiced.
- `NPCDialogueRequestData.forcedLine` (a `SpokenLine`) with text → NPC-initiated dialogue: `DialogueUI.OpenLine(npcName, line)` (no
  topics; any advance / Escape closes) — used by theft confrontations (`EntityBrain` Confronting).
- `forcedStartNode` non-null → NPC-initiated topic (`DialogueUI.OpenForcedTopic` + `StartTopic`, full graph context);
  with `forcedTopicThenTopics` the chain ends on the NPC's topic list instead of closing.
- Both `forcedLine` and `forcedStartNode` (`NPCPresence.RequestForcedTopic(node, openingLine)`) → the line is shown
  first through one reused runtime `TextDialogueNode` (no id / seen state) whose next node is the start node's
  `nextNode`.

---

## Choices: items, gold, give-item

- `SelectChoice` checks `ChoiceOption.requiredItem` (`HasChoiceItem`, player `_playerInventory`, wired on
  `Player.prefab`), pays `ChoiceOption.goldCost` (player `GoldSystem` → `_goldItem` coins in the NPC inventory), then
  consumes the item (or, with `ChoiceOption.giveToNpc`, moves it into the NPC's `InventorySystem` through
  `GiveItemToNpc`), and raises `ChoiceOption.signal` on `OnDialogueSignal`.
- A worn requiredItem counts as held (`_playerEquipment`, wired on `Player.prefab`): when no unit is loose in the bag
  it is unequipped first, after the gold check (`ChoiceItemRules.Locate`, `ChoiceItemRulesTests`).
- `requiredCount` (0 or 1 = one): several units go at once, all from the bag, all or nothing (`ChoiceItemRules.Holds`); the row reads
  "Give 3 Hare".
- A `ChoiceOption.requiredCategory` choice instead opens `_giveItemUI` (`SelectChoice` returns false, nothing
  applied); `CompleteGiveChoice(choice, node, item)` re-checks the item, pays the gold, moves one unit into the NPC's
  `InventorySystem` and runs the shared choice tail (`ApplyChoice`: seen, fact, `extraFacts`, signal, next node; chain end →
  `DialogueUI.RestoreTopics`).
- `ChoiceOption.closesDialogue` (`EndsConversation` = flag on and no `nextNode`; spec-arena-ready-closes-dialogue): the
  shared tail runs `NotifyTopicCompleted()` (topic played state) and then `Close()`, on both `SelectChoice` and
  `CompleteGiveChoice`; `DialogueUI` / `CompleteGiveChoice` only call `RestoreTopics` while `IsOpen` (`DialogueChoiceCloseTests`).
- `hideWhenMissing` choices are filtered out in `AdvanceToNode` (`HasChoiceGoods`).
- `ChoiceOption.extraFacts` (spec-dialogue-choice-extra-facts): more `DialogueFact`s the same answer establishes,
  recorded in `ApplyChoice` right after `dialogueFact` (so on `SelectChoice` and `CompleteGiveChoice`, never on a
  refused choice). An empty / Missing slot is skipped with a warning. Teaching choices inherit the field but don't
  apply it (nor their `dialogueFact`).
- `ChoiceOption.factionActs` (spec-faction-3-authoring-surface): join / leave / grant a rank / set a standing, applied
  in order, all or nothing (`PlayerFactionState.TryApply`, `Scripts/Factions/CLAUDE.md`). `CanApplyFactionActs` is checked
  first in `SelectChoice` and `CompleteGiveChoice` (before item and gold): refused → the choice applies nothing (no item,
  gold, seen, fact or signal). `DialogueUI` shows it **disabled** (no line). The acts run first in `ApplyChoice`, so the
  choice's facts / quests already see the new state. No `WorldStateManager` = refused. Teaching choices ignore them. Gate
  binding acts with memory conditions (faction facts) so the refusal stays a safety net.
- **Fines** (spec-faction-5-witnessed-murder-and-fine): a `PayFine` act adds the faction's current fine
  (`MurderRules.FineCost`, once per faction) to the choice's gold cost. `DialogueSystem.EffectiveGoldCost(choice)` is what
  `SelectChoice` / `CompleteGiveChoice` / `OpenGiveWindow` check and pay and what `DialogueUI` shows (red when unaffordable),
  read before `ApplyChoice` runs the act (which resets the unpaid count). Teaching choices ignore it. A `FineTopic` start
  node shows only while the player owes that NPC a fine (`ShunnedRules.OwesFineTo`), shunned or not
  (`GetCurrentStartNodes` → `TopicsWhenNotShunned`; a talk opener on it waits too).

---

## Shunned NPCs (spec-faction-4-shunned-behavior)

- The request carries `NPCDialogueRequestData.npcEntity`; `DialogueSystem` reads `ShunnedRules.ShunningFaction` **live** on
  every topic build (`GetCurrentStartNodes`, so `RestoreTopics` too) and on every shop node. Rules: `Scripts/Factions/CLAUDE.md`
  → Shunned.
- **Talk while shunned:** no kept topic → `OpenLine` with the brush-off line (closes; the requester's close request still
  closes it). Kept topics → `Open(kept)` + the line through the runtime line node (no next) → its end shows the filtered list
  (+ Farewell). The line is outside any topic: `_lineWithoutTopic` makes `NotifyTopicCompleted` record nothing.
- **Shop node while shunned** (reached from a kept chain, a forced topic included — trade is refused everywhere): the
  brush-off line instead of trade, ending the topic as usual (its `dialogueFact` is recorded, so quest progress through it
  never stalls).
- A choice that makes the NPC shun the player mid-talk filters the next topic list. NPC-initiated dialogue (forced lines,
  forced topics, toll stops) is unchanged; a `thenTopics` forced topic ends on the filtered list.
- Talk openers on topics that aren't kept stay pending (`NPCPresence.TryPlayTalkOpener`, not spent).

---

## Daily ration topic

- `DailyRationDialogueNode : StartDialogueNode` (Create → Game/Dialogue/Daily Ration Node): `item`, `perDay`, `noneLeftLine`,
  `notNowLine`. Row label = `DialogueSystem.TopicLabel` → `DailyRationRules.Label` ("My daily ration (2 left)"; `DialogueUI`
  asks the system for every topic label).
- `StartTopic` on it: NPC in its routine Sleep block (`NpcRoutine.CurrentActivity`, found from the requester; awake there =
  woken by the player) → `notNowLine`; none left → `noneLeftLine` (both through the runtime line node, ending on the topic
  list, nothing given); else one `item` into `_playerInventory` (refused → warning, nothing counted, topic list),
  `TakeDailyRation`, "Received: …" toast (`_onItemReceived` = `OnRewardItemReceived`) and the node's chain. Inventory
  full → `inventoryFullLine`, nothing counted. Empty node id / no item / no Core → warning, back to the topic list.
- Always repeatable: never marked seen (never dimmed / sorted down), its `dialogueFact` is ignored (`OnValidate` warns).
  As a forced topic its opening line is dropped so the checks still run. A suspended routine (story sequence) never refuses.
- The ration day starts at the NPC's wake hour (`NpcRoutine.TryGetWakeHour`; none → midnight, warned once), computed from
  `GameClock.Now` (`DailyRationRules.Period`), so a sleep skip, a load or an unloaded NPC reset it correctly. No clock = one
  endless day. Count keyed by the node id (one node per NPC), stored by `WorldStateManager` (`Data/Facts/CLAUDE.md`).

---

## Close requests and the trade window

- **Close request** (`OnDialogueCloseRequested`, `GameEventSO_DialogueCloseRequest` with the requesting
  `NPCPresence`): closes only when that NPC's request opened the current dialogue
  (`NPCDialogueRequestData.requester`, matched with `ReferenceEquals` — `ShouldCloseFor`,
  `DialogueCloseRequestTests`); forced lines have no requester.
- A trade window opened from a shop node outlives the dialogue (it closes before the trade opens); `NPCTradeUI`
  listens to the same close request itself and closes when it trades with the requester's `InventorySystem`. Staging also
  closes it when the player is hit or dies, or its trader is gone, down or fighting.
