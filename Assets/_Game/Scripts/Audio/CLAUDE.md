# CLAUDE.md — Assets/_Game/Scripts/Audio

> Music, sound effects, NPC voices, the mixer and audio settings (`Game.Audio` namespace). Spec:
> `spec-sfx-system-combat-footsteps.md`. Clip naming / import / ElevenLabs prompts: `Art/Sounds/CLAUDE.md`.

---

## Scripts

| Script | Purpose |
|--------|---------|
| `MusicPlayer` | On the `AudioManager` GO in `Core.unity` (+ its `AudioSource`, Output = `MainMixer/Music`). Loops `_explorationTrack` (2D, priority 0) with an unscaled-time fade-in (per-frame step capped at 0.1 s). Source volume = fade only — the setting is applied on the mixer. Missing clip → `GameLog.Warn` + disabled. |
| `MusicVolumeSettings` / `SfxVolumeSettings` / `VoiceVolumeSettings` | Static owners of the music (default 0.7, `settings.musicVolume`), SFX (default 0.8, `settings.sfxVolume`) and NPC voice (default 0.8, `settings.voiceVolume`) volumes. `PlayerPrefs`, device settings, never in save files. `Set` clamps, stores, raises `static event Changed` (no disk flush); `OptionsUI.OnScreenClose` flushes. `Changed` reset on `SubsystemRegistration`. |
| `AudioMixerVolumes` | On `AudioManager`. Applies the three settings to `MainMixer` exposed params `MusicVolume` / `SfxVolume` / `VoiceVolume` via pure `LinearToDecibels` (floor −80 dB) in `Start` and on `Changed`. |
| `SfxPlayer` | On `AudioManager`. Listens to `OnSfxRequested` (`GameEventSO_SfxRequest`); a pool of 24 child sources (`Sfx_NN`, Output = `MainMixer/SFX`, linear rolloff). Fully 3D cues farther than their `maxDistance` from the `AudioListener` are dropped (no voice, no cooldown). Free source, else the earliest-started is stolen. Cooldown per cue, or per (cue, emitter) when the request names one (`SfxRequest.emitter`: swings, NPC hurt grunts), no-repeat pick per cue and null-slot skip via pure `SoundCuePicker`. Empty cue → one `GameLog.Warn` per cue. |
| `SfxCooldowns` | Plain C# last-play table behind `SfxPlayer`'s cooldown: keyed (cue, emitter); null-emitter requests share one cooldown, never with emitter requests; past 256 entries a record drops those off cooldown. `SfxCooldownsTests`. |
| `SoundCueSO` (`ScriptableObjects/Audio/`) | A sound: clip variations, volume + jitter, pitch range, spatial blend, min/max distance, cooldown. Assets `Art/Sounds/SFX/Cue_<Name>.asset`. |
| `CombatAudioSO` (`ScriptableObjects/Audio/`) | `Data/Audio/CombatAudio.asset`: unarmed swing, hit flesh, block, perfect block, draw, sheathe, player hurt. Read by `PlayerCombat`, `EntityMeleeAttacker`, `PlayerHealth`. `ForHit(HitResult)` maps the outcome → cue (Dodged = none). |
| `NpcVoicePlayer` | On `AudioManager`. Every line an NPC says out loud: see **NPC voices** below. |
| `SpeechBurst`, `SpokenTextRules` (pure) | Group reactions (order, gaps, limit, no line twice, replace rule); "same words?" between a recording and the current text. `SpeechBurstTests`, `SpokenTextRulesTests`. |
| `NpcVoiceSO` / `NpcVoiceConfigSO` (`ScriptableObjects/Audio/`) | One person's clips (`Data/Audio/Voices/`), its ElevenLabs origin, and how each clip was made (plan, settings, source file), `Find(line)` → Found / Missing / Outdated; volume and range per delivery + group limits (`Data/Config/NpcVoiceConfig`). `NpcVoiceTests`, `NpcVoiceDataTests` (shipped assets). |
| `AudioOnsetMath` | Pure lead-in trim rule for generated clips (5 ms envelope; event = first window ≥ 25 % of peak, walked back while ≥ 3 %; 10 ms pre-roll; fade-in). Used by the editor tool `Tools/Audio/Trim Clip Onsets` (`Editor/Audio/AudioOnsetTrimmer`, workflow in `Art/Sounds/CLAUDE.md`). `AudioOnsetMathTests`. |
| `FootstepEmitter` + pure `FootstepStride` | Player root. Distance-based steps from grounded horizontal travel (walk 1.4 m / run 1.9 m, run ≥ 4.5 m/s). `isGrounded` gets a 0.15 s grace (it drops out on slopes / step edges); teleport (> 2 m/frame) or longer airtime resets; < 0.5 m/s only pauses. An optional `IFootstepGate` on the same GO (`PlayerStateManager.SuppressFootsteps`: dead, dodging, attacking, staggered / knocked down, swimming, executing) mutes and resets. |

## Ambience (spec-area-1-nordic-mountains)

Three small components, placed in a scene (Area 1: `MountainLife/Sounds`, by `MountainLifePlacer`), pure parts in `AmbienceRules` (`MountainLifeTests`):

- **`AmbientLoop`**: a looping clip through its own source on the SFX group (`SfxPlayer` plays one-shots only). Either everywhere in its `_region` box, faded over `_fade` metres
  outside it (wind), or along `_path` (water): the source slides to the nearest point of the line, so one source does a whole river. `_underRoof`: share of it heard under cover.
- **`AmbientCalls`**: a cue now and then (`_seconds`) from a random direction round the listener, inside its region and `_hours` (from > to passes midnight).
- **`AmbientListener`**: where the ears are, and whether a roof is over them; one check shared by all.

## Where sounds are raised

| Sound | Raised by |
|-------|-----------|
| Swing | `PlayerCombat.OnHitboxEnable` (after its attacking guard) — equipped weapon read live from `EquipmentSystem` (not the `_currentWeaponSO` cache), `WeaponArchetypeSO.swingSound`, unarmed → `unarmedSwing`. AI: `EntityMeleeAttacker.CommitSwing` (first hit window of each attack state, once per state) when `_swingSounds` is on (`NPC_base Variant`; off on monsters): wielded weapon's `archetype.swingSound`, fists and kicks → `unarmedSwing` (spec-npc-swing-whooshes). Both pass themselves as emitter. |
| Hit / block / perfect block | `PlayerCombat.ResolveHit` (player melee + arrows) and `EntityMeleeAttacker.HandleHit`, at the hit point |
| Draw / sheathe | `PlayerCombat.OnWeaponSwapEvent` only (not the interrupt nets / watchdog); armed, non-bow; `IsInCombat` = draw |
| Player hurt | `PlayerHealth.TakeDamage` while still alive after the hit (no grunt on the killing blow; 2D cue) |
| NPC hurt | `EntityHealth.TakeDamage` on a hit that leaves it alive and conscious (also while staggered; none on the killing / knockout blow or on an unconscious body) — its optional `_hurtCue`, set to `Cue_NpcHurt` on `NPC_base Variant` only (monsters silent). The NPC is the emitter, so the 0.1 s cooldown is its own: two NPCs hurt by one sweep both grunt |
| Monster warning | `EntityBrain.TransitionToWarning` — the optional `Entity._warningCue` (wolf, rat, spider; empty on humanoid NPCs = silent). No emitter on purpose: a group shares the cue's 0.4 s cooldown and is heard once |
| Monster attack | `EntityMeleeAttacker.NotifyAttackStateEntered`, on the first frame of the wind-up — the optional `Entity._attackCue` (wolf, rat, spider; empty on humanoid NPCs = silent). The creature is the emitter: several biters are each heard |
| NPC heavy blow | `EntityMeleeAttacker.NotifyAttackStateEntered`, on the first frame of the wind-up, `_swingSounds` on — combo finisher → `CombatAudioSO.npcFinisherTell`, kick → `npcKickTell` (`Scripts/AI/COMBAT.md` → Heavy-blow warnings). The NPC is the emitter; the usual whoosh still follows at the hit window |
| Footsteps | `FootstepEmitter` (muted while swimming) |
| Quest started / completed / failed | `QuestBannerUI` when the banner appears (2D cues, `Scripts/UI/HUD/CLAUDE.md` → Quest banner) |
| Pickpocket twitch / take / caught | `PlayerPickpocket` (2D cues): the twitch tell, a successful take, a catch (`Scripts/World/INTERACTION.md` → Pickpocketing) |
| Water splash / exit / stroke | `PlayerSwimming`. Stroke every `swimStrokeDistance` m; no exit sound when the volume vanishes, no splash on a teleport |

---

## NPC voices (spec-npc-voice-system)

`EntityBrain` / `ArrivalSequence` / `DialogueSystem` raise `OnSpeechRequested` (`SpeechRequest`) → `NpcVoicePlayer` picks
the line, finds its clip in the speaker's `NPCEntity.Voice`, plays it in 3D (pool of 8, `MainMixer/Voice`, moved to the
speaker every frame) and raises `OnSpeechBubbleRequested` on the same frame. It is the **only** raiser of that channel.

- **A line is `(source asset, id)`**, never a list position: `BarkSetSO` entries carry an id given once by `OnValidate` and
  never reused; a `DialogueNode` is its own source (id 0). A clip also stores the text it was recorded from: other
  punctuation or capitals still play, any changed word = outdated = muted.
- **No usable clip → subtitle only**, one warning per voice and line per session (one per NPC without a voice). Never
  another voice's clip. Fallback strings in code are `SpokenLine.Unvoiced` (no lookup, no warning).
- **Ambient barks** wait for `LateUpdate`, so all the NPCs reacting on that frame are ordered (priority, then nearest): 3
  speak at most, 0.3–0.8 s apart, never the same line twice; the others stay silent (they still act). An NPC already talking
  takes a place like the others, and needs an equal or higher priority. A bark more important than the whole group
  ("Thief!" after sneak warnings) opens a new group and drops the waiting lines. Past `groupRange` (25 m) nothing is said.
- A **story line** replaces and cancels the ambient barks of its speaker, and no ambient bark replaces it.
- **Story lines** (`EntityBrain.Say`) and **dialogue lines** (`SpeechRequest.dialogue`, text shown by the window) are
  outside the group.
- **`OnSpeechCut`**: `Voice` (a hit: the subtitle stays; raised before `HealthChanged` so the bark the hit causes isn't cut),
  `Everything` (knockout, death: waiting lines too), `DialogueOpened` / `DialogueLine` / `DialogueClosed` (`DialogueSystem`).
  Barks raised while a dialogue is open are dropped.
- "Subtitles" / "Show barks" hide text only: voices follow the Voices volume. Voices pause at `timeScale` 0.
- **Add clips:** `Tools/Audio/NPC Voices` (below), never by hand.

### Lip sync (spec-npc-talking-head-prototype)

- `NpcVoicePlayer` publishes each clip it starts in `Game.Core.SpeechPlayback` (static: speaker → clip, mouth track, playback
  time) and removes it wherever it stops the source. Faces poll it: `Play` and `ReleaseSource` are the only two
  places that may start / stop a voice source.
- `VoiceClip.mouth` (`MouthTrack`, ~70 bytes a clip) holds the mouth positions **of that take**: a new recording starts empty,
  so run `Tools/Audio/Make Lip Sync Data` on the voice asset again (only fills the empty ones). Without it the lips stay
  closed (one warning per clip), and `TalkingHeadTests` fails for NPCs with a talking head.
- `LipSyncBaker` runs Rhubarb Lip Sync (MIT) with the recorded words, several clips at a time (90 clips ≈ 1 min). It is
  not in git: unzip the 1.14.0 Windows release (github.com/DanielSWolf/rhubarb-lip-sync) so that
  `Tools/Voices/rhubarb/rhubarb.exe` exists, with its `res/` folder.

### Voice clip tools (spec-voice-clip-tools, `Editor/Audio/Voices/`)

Recording workflow and folders: `Art/Sounds/CLAUDE.md` → *NPC voices*.

| Script | Purpose |
|--------|---------|
| `NpcVoicesWindow` | `Tools/Audio/NPC Voices`: the NPCs using the voice (click = select), state of every line, write the script, import the recording, Keep / Record again. |
| `VoiceLineCatalog` | Which lines a voice needs. Shared = `Data/NPCs/Barks/` + voiced nodes of `Data/NPCs/Shared/`; a set or voiced node in an NPC's folder belongs to the NPCs of that folder. The only link is `NPCEntity._voice`: any number of NPCs per voice. A voice needs the shared lines at least one of its NPCs can say (not replaced by an own set; a brush-off only from its own factions; member-defend lines only with someone to defend) + the own lines of the NPCs that keep it; those of an NPC with `_voiceIsTemporary` are never requested. No NPC yet = every shared line. `SharedBarks` mirrors the call sites of `EntityBrain`: **a new `BarkKind` needs a line there.** |
| `VoiceReport` | Ok / Review / Missing / Outdated per line, orphans, clips no NPC of the voice says, its NPCs and how far their own lines are. Must agree with `NpcVoiceSO.Find` (tested). MCP: `VoiceReport.Everything()`. |
| `VoiceCasting` | Steps of `/NPC:voice`, for MCP: `Overview(npc)` (each voice, what it lacks for that NPC), `Create`, `VoiceDialogues`, `WriteScript`, `Link` (refused while the NPC would have silent lines). |
| `VoiceScript`, `VoiceRecordingImporter` | Script with the acting tags; recording → clips + `VoiceRecording` data in the voice asset. Refuses a recording without a plan. The script keeps the voice's origin and the plan of each recording; `WhyNotStored` = which takes never replace another. |
| `VoiceWordAligner`, `VoiceCutter` (pure) | Script ↔ heard words (starting a line costs a little, or a skipped line takes a word it shares with its neighbour); cut at the quiet around the words, trim, one gain per clip to the loudness of its delivery. `VoiceRecordingCutTests`. |
| `VoiceReleaseCheck` | Build preprocessor: a non-Development build fails while any clip isn't `VoicePlan.Paid`. Menu `Tools/Audio/Check Voices For Release`. |
| `VoicesListFile` | Generates `Art/Sounds/voices/VOICES.md`. `VoiceReportTests` fails when it is out of date (an NPC changed voice): press **Update VOICES.md**. |

`Tools/Voices/recognise.py` finds the words with the playtest environment (`Tools/Playtest/.venv`); it listens
again to sound left without words (the model skips lines on the edges of its 30 s windows). A line "not recognised" beside
"sound in no line" is usually there: check it before recording it again. An import run through MCP
can outlive the tool's reply: read the console, don't start it again.

## Rules

- Gameplay **never owns an `AudioSource` for one-shots** — raise `OnSfxRequested` (`GameEventSO_SfxRequest.Play(cue, pos)`,
  null cue = silent). A sound several actors make at once (a swing, a grunt) passes its emitter
  (`Play(cue, pos, this)`), or one actor's play swallows the others' within the cue's cooldown. No singleton / static locator for `SfxPlayer`. Speech goes through `OnSpeechRequested`.
- **Latency:** sounds are raised on the gameplay frame (hit sweep, `HitboxEnable`, `TakeDamage`) — never offset a call site to
  hide a late clip; trim the clip (`Art/Sounds/CLAUDE.md`). DSP buffer = Good Latency (512, `ProjectSettings/AudioManager`);
  1024 added ~40 ms of output delay (4 buffers × 512 more frames at 48 kHz).
- Audio lives in `Core.unity` (always loaded). Never add `DontDestroyOnLoad` or a singleton for it.
- Music keeps playing while paused (`timeScale = 0`). Fades must use `Time.unscaledDeltaTime`.
- `AudioMixer.SetFloat` is ignored in `Awake` — apply mixer params in `Start` or later.
- Subscribers to the static `*VolumeSettings.Changed` events must unsubscribe in `OnDisable`.
- **No footstep animation events**: locomotion is a blend tree (blended clips double-fire events) and NPC animators sharing
  `Humanoid_Template` would log "AnimationEvent has no receiver".
- `MainMixer.mixer` (`Art/Sounds/`) was built with internal `AudioMixerController` APIs via reflection
  (`CreateMixerControllerAtPath`, `CreateNewGroup`, `AddChildToParent`, `AddExposedParameter` + rename in `exposedParameters`).
  A new group / exposed param: use the Audio Mixer window, or the same reflection (skip `AddGroupToCurrentView`: the mixer has
  no saved view and it throws).
- Music clips live in `Art/Music/`, named `Music_<PascalName>`. Import as **Streaming**, **Vorbis** ~70, Preload off,
  Load In Background on.
