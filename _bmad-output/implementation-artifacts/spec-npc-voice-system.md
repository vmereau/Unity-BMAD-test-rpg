---
title: 'NPC voice system: voiced barks and shared dialogue lines'
type: 'feature'
created: '2026-12-15'
status: 'done'
baseline_commit: 'a56dda2ea9285463be2275f438e2c5c68d820918'
context:
  - '{project-root}/_bmad-output/project-context.md'
  - '{project-root}/_bmad-output/forge/generic-npc-voices/forged-idea.md'
  - '{project-root}/_bmad-output/forge/generic-npc-voices/bark-lines.md'
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** NPC barks and shared dialogue lines are subtitles only. Lines have no stable identity to tie a clip to, some bark sets can't be overridden per character, and several witnesses bark the same line on the same frame.

**Approach:** Give every line an id and a delivery, every NPC a voice, and route all spoken lines through one player that finds the clip (line + voice), plays it in 3D on the speaker, shows the subtitle with it, and limits group reactions.

## Boundaries & Constraints

**Always:**
- A clip belongs to one line and one voice and stores the text it was recorded from. Reordering, inserting or renaming lines or sets never moves a clip to another line.
- No usable clip = subtitle only + one `GameLog.Warn` per line and voice per session. Never another voice's clip.
- Text changed since recording: only punctuation or capitals = plays; any word = muted, same warning (says "outdated").
- Own set for a bark kind wins over the shared one, in the NPC's own voice. No own set = behaviour as today.
- Group reactions (ambient barks, not story lines): nearest to the listener speaks now, the next two 0.3–0.8 s apart, three at most, no line twice. The rest still act, without voice or subtitle.
- Subtitle and voice start together; the subtitle lasts at least as long as the clip.
- A hit cuts the voice (subtitle stays). A replacing line cuts it. Knockout, death or despawn cuts voice, subtitle and waiting line. A bark caused by the hit itself is not cut by that hit.
- Opening a dialogue stops playing barks and drops waiting ones; advancing or closing the dialogue cuts its line. Voices pause at `timeScale` 0.
- Volume and range per delivery live in a config SO: shout > plain > threat > whisper, shout no farther than the 25 m subtitle range.
- Voice volume has its own slider and mixer group. "Subtitles" and "Show barks" hide text only.

**Ask First:** changing any approved line text; changing when or why an NPC barks; a save-format change.

**Never:** clip import or trimming, missing-clip report, release check, recording plan per clip; voicing character topics; random voice assignment; generating audio.

**Voices:** `male_voice_1` = Wyatt, `male_voice_2` = Sawyer. Marked temporary:
- Wyatt: Voss, Brann, Aldric, Pell, Osric, Dace, Hobb, Blacksmith, Garrick, Harl, Gorm.
- Sawyer: Ketch, Tob, Pim, Gerrit, Bren, Tam, Edwy, Storekeeper, Osgar, Warehouse Guard, Corvin.

Not temporary: left arrival guard = Wyatt; right arrival guard, bandit = Sawyer. Sandbox NPCs: none.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Clip exists | Wyatt NPC says "Thief!" | Wyatt's clip on the moving NPC + subtitle | N/A |
| No clip | Wyatt NPC says "Stop right there!" | Subtitle only | Warn once |
| Outdated | TrespassScold line 3 (clip says "…you'll regret it") | Subtitle / window text only | Warn once, "outdated" |
| No voice | Sandbox NPC barks | Subtitle only | Warn once per NPC |
| Group | 5 witnesses, one theft | 3 speak, nearest first, 3 different lines; 5 chase | N/A |
| Small set | Every line of the set already used in the burst | That NPC stays silent | N/A |
| Waiting speaker knocked out | Queued bark | Never shown, never heard | N/A |
| Beyond voice range | Threat from 20 m | Subtitle only | No warning |

</frozen-after-approval>

## Code Map

- `ScriptableObjects/Dialogue/BarkSetSO.cs` -- `string[] _lines`, `GetRandomLine`, `PickIndex`; 27 assets (21 in `Data/NPCs/Barks/`, 5 arrival, 1 Brann)
- `ScriptableObjects/Dialogue/DialogueNode.cs`, `NPCDialogueRequestData.cs` -- node text; `forcedLine` string
- `ScriptableObjects/Entities/NPC/NPCEntity.cs`, `WitnessProfileSO.cs`, `ScriptableObjects/Config/CombatConfigSO.cs` -- bark set sources; `_brushOffBarks` already per NPC
- `Scripts/AI/EntityBrain.cs` -- every bark call site (`RaiseSpeechBubble`, `Say`, 9 no-repeat indexes), `TransitionToConfronting`, `TryOfferReturn`
- `Scripts/AI/EntityHealth.cs` -- `ApplyDamage` (hit), `KnockOut`, `Die`; raise the cut before `HealthChanged`, which triggers the friendly warning
- `Scripts/AI/NPC/NPCPresence.cs`, `Scripts/World/DialogueSystem.cs`, `Scripts/Factions/ShunnedRules.cs`, `Scripts/World/Story/ArrivalSequence.cs` -- forced, brush-off and story lines
- `Scripts/UI/HUD/SpeechBubbleUI.cs` -- subtitle display, one per speaker, max 3
- `Scripts/Audio/SfxPlayer.cs`, `AudioMixerVolumes.cs`, `SfxVolumeSettings.cs`; `Scripts/UI/Screens/OptionsCatalog.cs` `AudioRows` -- patterns to follow
- `OnSpeechBubbleRequested` is wired only in `Entity_base.prefab` and `UICanvas.prefab`; `AudioManager` is in `Core.unity`

## Tasks & Acceptance

(paths under `Assets/_Game/`)

**Execution:**
- [x] `ScriptableObjects/Dialogue/` -- `BarkSetSO` entries `{id, text, delivery}`, ids assigned once in `OnValidate`, never reused; `SpokenLine` (source asset, id, text, delivery); `BarkKind`; voiced flag + delivery on `DialogueNode`
- [x] `ScriptableObjects/Audio/` -- `NpcVoiceSO` (clips by source + id + recorded text, lookup result found / missing / outdated), `NpcVoiceConfigSO` (per-delivery volume and range, burst limits)
- [x] `NPCEntity.cs` -- `_voice`, `_voiceIsTemporary`, own bark sets by `BarkKind`, one resolver used by every call site
- [x] `ScriptableObjects/Events/` -- `OnSpeechRequested`, `OnSpeechCut` channels + assets; `OnSpeechBubbleRequested` is then raised only by the voice player
- [x] `Scripts/Audio/` -- `NpcVoicePlayer` (pooled sources following speakers), pure `SpeechBurst` and `SpokenTextRules`, `VoiceVolumeSettings`; `AudioMixerVolumes` + `MainMixer` Voice group; "Voices" row in `OptionsCatalog`
- [x] `EntityBrain`, `EntityHealth`, `NPCPresence`, `DialogueSystem`, `ShunnedRules`, `ArrivalSequence` -- pass lines instead of strings, raise the cuts; `SpeechBubbleUI` releases a cut speaker's subtitle
- [x] Data -- migrate the 27 sets keeping text and order, deliveries from `bark-lines.md` (arrival sets: Stray = shout, rest = plain); flag the 3 spoken `TheftReturn` nodes (threat); Voss and Ketch own sets (part 2) in their NPC folders; two voice assets with the 10 test clips; assign voices
- [x] Wiring -- `Entity_base`, `UICanvas`, `Player.prefab` (`DialogueSystem`), `Core.unity`
- [x] `Assets/Tests/EditMode/` -- matrix cases for the pure rules and lookup, id stability (reorder, insert, delete, duplicate), own-set resolution, data checks (unique ids, deliveries, all NPC voices); update `BarkSetTests`, `ShunnedBehaviorTests`
- [x] Docs -- owning CLAUDE.md files (Audio, AI, HUD, NPC data, `DIALOGUE.md`), `bark-lines.md` and `forged-idea.md` status

**Acceptance Criteria:**
- Given the migrated assets, when compared with the old ones, then every line's text and order is unchanged.
- Given Voss or Ketch in a situation listed in part 2, when they bark, then only their own lines are used; other NPCs keep the shared ones.
- Given a theft scold with goods to return, when the window opens and advances, then each line is looked up in the NPC's voice and stops on advance or close.
- Given Voices at 0 %, when NPCs bark, then subtitles show as before and nothing is heard; music and effects are unaffected.
- Given the arrival sequence, when it plays, then its lines still show with "Show barks" off and are never dropped by the limit.

## Design Notes

A line is identified by its set asset plus a number, not by list position or set name, so a duplicated set never shares clips with the original. The recorded text is a second guard.

Barks raised in one frame are collected and ordered by priority, then distance, in `LateUpdate`, so a lone bark still starts on its own frame. Later barks join the burst while it has room.

A bark more important than everything said in the group ("Thief!" after sneak warnings) opens a new group; an NPC already talking takes a place like the others. Past 25 m an ambient bark is neither said nor shown.

The player picks the line rather than the NPC: only it knows what the burst already used. Dialogue-window lines are picked by the caller and bypass the burst.

## Verification

**Commands:**
- Unity MCP `run_tests` EditMode -- expected: all pass, new test classes present, no `error CS` in the console
- `quest_report audit` -- expected: no new issues

**Manual checks (play mode from `Core.unity`):**
- Theft in front of several NPCs; trespass scold; Company brush-off; hit and knock out a speaking NPC; pause; Voices slider; arrival.

**Results (2026-12-15):** EditMode 3515 / 3518 (the 3 failures are the known `GoldLootTests` ×1 and `LakeShoreTests` ×2); audit 0 errors; every manual check seen in play mode, with reactions raised by script and playback checked by state, not by ear.

**Review:** three reviewers. Fixed: speakers already talking bypassed the group, a bark set could stay silent for good, a waiting bark cut a story line, far barks took subtitle slots, player death left the dialogue open, threat and plain had the same volume.

## Suggested Review Order

**Who speaks, and when**

- Every ambient bark passes here: range, priority, place in the group
  [`NpcVoicePlayer.cs:206`](../../Assets/_Game/Scripts/Audio/NpcVoicePlayer.cs#L206)

- Barks are collected for a frame, then ordered; waiting lines start here
  [`NpcVoicePlayer.cs:175`](../../Assets/_Game/Scripts/Audio/NpcVoicePlayer.cs#L175)

- A story line cancels its speaker's barks and is never replaced
  [`NpcVoicePlayer.cs:246`](../../Assets/_Game/Scripts/Audio/NpcVoicePlayer.cs#L246)

- Pure group rules: spacing, escalation, no line twice
  [`SpeechBurst.cs:30`](../../Assets/_Game/Scripts/Audio/SpeechBurst.cs#L30)

**Which clip**

- Missing or outdated clip: subtitle only, one warning
  [`NpcVoicePlayer.cs:317`](../../Assets/_Game/Scripts/Audio/NpcVoicePlayer.cs#L317)

- Lookup by source, id and recorded words
  [`NpcVoiceSO.cs:42`](../../Assets/_Game/ScriptableObjects/Audio/NpcVoiceSO.cs#L42)

- Ids are given once and never reused
  [`BarkSetSO.cs:71`](../../Assets/_Game/ScriptableObjects/Dialogue/BarkSetSO.cs#L71)

**Where lines come from**

- The only bark entry point; resolves the NPC's own set
  [`EntityBrain.cs:1166`](../../Assets/_Game/Scripts/AI/EntityBrain.cs#L1166)

- Own set with lines wins, else the shared one
  [`NPCEntity.cs:72`](../../Assets/_Game/ScriptableObjects/Entities/NPC/NPCEntity.cs#L72)

- Dialogue window lines: spoken, cut on advance
  [`DialogueSystem.cs:223`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L223)

**What stops a voice**

- Hit cut comes before HealthChanged, so the bark it causes survives
  [`EntityHealth.cs:218`](../../Assets/_Game/Scripts/AI/EntityHealth.cs#L218)

- Cut kinds: hit, knockout, dialogue
  [`NpcVoicePlayer.cs:138`](../../Assets/_Game/Scripts/Audio/NpcVoicePlayer.cs#L138)

- Death now closes the dialogue too
  [`DialogueSystem.cs:107`](../../Assets/_Game/Scripts/World/DialogueSystem.cs#L107)

**Peripherals**

- Volume and range per delivery
  [`NpcVoiceConfigSO.cs:33`](../../Assets/_Game/ScriptableObjects/Audio/NpcVoiceConfigSO.cs#L33)

- Voices slider
  [`OptionsCatalog.cs:245`](../../Assets/_Game/Scripts/UI/Screens/OptionsCatalog.cs#L245)

- Player behaviour tests, one per review finding
  [`NpcVoicePlayerTests.cs:105`](../../Assets/Tests/EditMode/NpcVoicePlayerTests.cs#L105)

- Shipped data checks
  [`NpcVoiceDataTests.cs:23`](../../Assets/Tests/EditMode/NpcVoiceDataTests.cs#L23)
