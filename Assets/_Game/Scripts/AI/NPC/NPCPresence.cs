using System.Collections.Generic;
using Game.Core;
using Game.Dialogue;
using Game.Economy;
using Game.Factions;
using Game.Inventory;
using Game.NPC;
using Game.World;
using UnityEngine;

namespace Game.AI
{
    public class NPCPresence : EntityPresence
    {
        private const string TAG = "[NPC]";

        [SerializeField] private GameEventSO_NPCDialogueRequest _onDialogueRequested;
        [Tooltip("Raised by RequestDialogueClose (OnDialogueCloseRequested): closes the dialogue this NPC opened.")]
        [SerializeField] private GameEventSO_DialogueCloseRequest _onDialogueCloseRequested;
        [Tooltip("Optional: the player can't talk to this NPC until this fact is true (e.g. Fabien before the arrival event). " +
                 "Loot and NPC-forced topics are unaffected. An ElapsedFact delays it.")]
        [SerializeField] private Fact _availableAfter;
        [Tooltip("Things this NPC brings up once on the player's next \"Talk\" (first pending wins), before its topic list.")]
        [SerializeField] private List<NpcTalkOpener> _talkOpeners = new List<NpcTalkOpener>();
        [Tooltip("Raised when the player presses E on the \"Pickpocket\" prompt (spec-pickpocket-core); PlayerPickpocket runs the attempt. Unwired = no pickpocketing on this NPC.")]
        [SerializeField] private GameEventSO_PickpocketRequest _onPickpocketRequested;

        private FactionMember _factionMember;
        private EntityBrain _brain; // same-GO, optional: no opener while it chases / scolds a thief
        private EntityPerception _perception;
        private PickpocketPockets _pockets; // optional: marked items beyond coins
        private GoldSystem _purse;          // the coins layer (with any coin items)
        private readonly PocketLayer[] _pocketSteps = new PocketLayer[3];
        private int _pickpocketFrame = -1;
        private PickpocketPrompt _pickpocketCached;
        private const string PICKPOCKET_PROMPT = "Pickpocket";
        private const string NOTHING_TO_STEAL_REASON = "Target has nothing to pickpocket";
        private bool _closeEventWarned;

        /// <summary>
        /// While set, "Talk" opens this topic alone and then closes: what he is doing leaves him no time for the rest (e.g. a
        /// man sparring in the ring). His talk openers wait. Set and cleared by whoever keeps him busy; never saved.
        /// </summary>
        public StartDialogueNode BusyTopic { get; set; }

        private static bool s_noPlayerWarned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => s_noPlayerWarned = false;

        /// <summary>
        /// True when this NPC's faction and the player's are hostile (either direction). The player's faction is
        /// read live from <see cref="TargetRegistry.Player"/> — no player gone → not hostile.
        /// </summary>
        private bool IsHostileToPlayer
        {
            get
            {
                FactionMember player = TargetRegistry.Player;
                if (player == null)
                {
                    if (!s_noPlayerWarned)
                    {
                        s_noPlayerWarned = true;
                        GameLog.Warn(TAG, "No player FactionMember registered (TargetRegistry.Player) — hostile NPCs will offer dialogue");
                    }
                    return false;
                }
                return _factionMember != null && PlayerRelationship.AreHostile(_factionMember.Faction, player.Faction);
            }
        }

        // Dead / unconscious with loot → "Loot"; empty → no verb (an executable body still takes focus for [F]);
        // alive & hostile → no prompt; asleep → "Wake"; alive → "Talk" (CanInteract still hides "Talk" in combat or staggered).
        // Pickpocket intent (sneaking, trained, unseen, mark not alert / suspicious) → "Pickpocket" replaces Wake / Talk,
        // shown disabled when too far or nothing is reachable (spec-pickpocket-core, spec-npc-interaction-prompt-unify).
        public override string InteractPrompt =>
            IsDown ? (IsLootable ? "Loot" : string.Empty)
            : IsHostileToPlayer ? string.Empty
            : PickpocketState != PickpocketPrompt.Hidden ? PICKPOCKET_PROMPT
            : IsAsleep ? WAKE_PROMPT
            : !IsAvailable ? string.Empty : "Talk";

        /// <summary>Why the "Pickpocket" verb is shown disabled ("" = enabled, or another verb shows).</summary>
        public override string DisabledReason =>
            IsDown || IsHostileToPlayer ? string.Empty
            : PickpocketState switch
            {
                PickpocketPrompt.TooFar => InteractionFocus.TOO_FAR_REASON,
                PickpocketPrompt.NothingToSteal => NOTHING_TO_STEAL_REASON,
                _ => string.Empty,
            };

        // Interactable when a non-empty or executable body (loot / execute) OR alive, out of combat and not hostile
        // (dialogue / pickpocket). In combat, hostile & alive, or an emptied dead body → no interaction.
        public override bool CanInteract => IsLootable || IsExecutable ||
            (!IsOnLadder && IsAliveAndOutOfCombat && !IsHostileToPlayer && (IsAvailable || IsAsleep || PickpocketState != PickpocketPrompt.Hidden));

        /// <summary>An available Pickpocket verb is a theft: red prompt / outline (no Ownership behind it). A disabled one is not.</summary>
        public override bool IsIllegalAction => !IsDown && !IsHostileToPlayer && CanPickpocket;

        /// <summary>True when E would start a pickpocket attempt now (<see cref="PickpocketPrompt.Available"/>).</summary>
        public bool CanPickpocket => PickpocketState == PickpocketPrompt.Available;

        /// <summary>
        /// The pickpocket prompt (<see cref="PickpocketRules.Evaluate"/>), computed once per frame. Hidden unless the player
        /// sneaks and is trained, this NPC is alive, out of combat, not hostile, Idle / Patrolling / asleep (not
        /// <see cref="PickpocketMarkState.Alert"/>), not suspicious, and its own theft sight misses the player. Then
        /// NothingToSteal when its pockets hold nothing the player's tier reaches, TooFar beyond the reach, else Available.
        /// Needs the request channel and a published <see cref="PickpocketGate.Config"/>.
        /// </summary>
        public PickpocketPrompt PickpocketState
        {
            get
            {
                if (_pickpocketFrame == Time.frameCount) return _pickpocketCached;
                _pickpocketFrame = Time.frameCount;
                _pickpocketCached = EvaluatePickpocket();
                return _pickpocketCached;
            }
        }

        private PickpocketPrompt EvaluatePickpocket()
        {
            PickpocketConfigSO config = PickpocketGate.Config;
            if (config == null || _onPickpocketRequested == null || _brain == null || PickpocketGate.AttemptActive)
                return PickpocketPrompt.Hidden;
            if (PickpocketGate.PlayerTier == PickpocketTier.None || IsDown || !IsAliveAndOutOfCombat || IsHostileToPlayer)
                return PickpocketPrompt.Hidden;
            FactionMember player = TargetRegistry.Player;
            if (player == null || player.StealthTarget == null || !player.StealthTarget.IsSneaking) return PickpocketPrompt.Hidden;
            PickpocketMarkState state = _brain.GetPickpocketMarkState(config.walkingSpeed);
            bool suspicious = _perception != null && _perception.IsSuspicious;
            // Cheap checks first; the sight raycast only when they pass.
            if (!PickpocketRules.HasIntent(true, PickpocketGate.PlayerTier, state, suspicious, false))
                return PickpocketPrompt.Hidden;
            if (_brain.SeesTheftBy(player)) return PickpocketPrompt.Hidden;
            Vector3 offset = player.Transform.position - transform.position;
            offset.y = 0f;
            int reachable = Inventory == null && _purse == null
                ? 0 // nothing to reach into
                : PickpocketPockets.BuildSteps(Inventory, _purse, _pockets, PickpocketGate.PlayerTier, _pocketSteps);
            return PickpocketRules.PromptState(offset.magnitude, config.reach, reachable);
        }

        private const string WAKE_PROMPT = "Wake";

        // Sleeping in its routine bed (EntityBrain Sleeping): E wakes it instead of talking.
        private bool IsOnLadder => _brain != null && _brain.IsOnLadder; // both hands busy: no talk, no pickpocketing
        private bool IsAsleep => _brain != null && _brain.IsAsleep;

        // No gate, or its fact is set. No WorldStateManager (scene played alone) → available.
        private bool IsAvailable
        {
            get
            {
                if (_availableAfter == null) return true;
                WorldStateManager wsm = WorldStateManager.Instance;
                return wsm == null || wsm.GetFact(_availableAfter);
            }
        }

        protected override void Awake()
        {
            base.Awake();
            _factionMember = GetComponent<FactionMember>();
            _brain = GetComponent<EntityBrain>();
            _perception = GetComponent<EntityPerception>();
            _pockets = GetComponent<PickpocketPockets>();
            _purse = GetComponent<GoldSystem>();
        }

        public override void Interact()
        {
            if (Data == null) return;

            if (IsDown)
            {
                base.Interact(); // loot the corpse / unconscious body via the shared container pipeline
                return;
            }
            if (IsHostileToPlayer)
            {
                GameLog.Info(TAG, $"{gameObject.name} is hostile to the player — dialogue interaction blocked");
                return;
            }
            if (_combatState != null && _combatState.IsInCombat)
            {
                GameLog.Info(TAG, $"{gameObject.name} is in combat — dialogue interaction blocked");
                return;
            }
            PickpocketPrompt pickpocket = PickpocketState;
            if (pickpocket != PickpocketPrompt.Hidden)
            {
                // A disabled Pickpocket never falls back to Wake / Talk (InteractionSystem already skips E on it).
                if (pickpocket == PickpocketPrompt.Available)
                    _onPickpocketRequested.Raise(new PickpocketRequest { mark = transform });
                return;
            }
            if (IsAsleep)
            {
                _brain.WakeByPlayer(); // grumble bubble, no dialogue; Talk once it's up
                return;
            }
            if (!IsAvailable)
            {
                GameLog.Info(TAG, $"{gameObject.name} is not available until {_availableAfter.name} — dialogue blocked");
                return;
            }
            if (BusyTopic != null && RequestForcedTopic(BusyTopic)) return;
            if (TryPlayTalkOpener()) return;
            RaiseDialogueRequest(null);
        }

        // First pending opener: opens its topic, then the topic list. Played is set only if the dialogue really opened
        // (DialogueSystem unlocks the cursor synchronously; it ignores a request while another dialogue is open).
        // No WorldStateManager → none. Not while this NPC chases / scolds a thief: its scold comes first.
        private bool TryPlayTalkOpener()
        {
            WorldStateManager wsm = WorldStateManager.Instance;
            if (wsm == null || _talkOpeners.Count == 0) return false;
            bool chasingThief = _brain != null && _brain.IsChasingThief;
            // While a faction of this NPC shuns the player, only openers on kept topics play; the others stay pending.
            NPCEntity npc = Data as NPCEntity;
            bool shunned = ShunnedRules.ShunningFaction(npc, wsm.Factions) != null;
            for (int i = 0; i < _talkOpeners.Count; i++)
            {
                NpcTalkOpener opener = _talkOpeners[i];
                if (opener == null) continue;
                if (!opener.IsComplete)
                {
                    GameLog.Warn(TAG, $"{gameObject.name}: talk opener {i} needs a condition, a topic and a played fact — skipped");
                    continue;
                }
                if (!TalkOpenerRules.IsPending(true, wsm.GetFact(opener.condition), wsm.GetFact(opener.played), chasingThief))
                    continue;
                if (shunned && !ShunnedRules.KeepsTopic(opener.topic, npc, wsm.Factions))
                {
                    GameLog.Info(TAG, $"{gameObject.name}: opener '{opener.topic.name}' held back — the player is shunned");
                    continue;
                }
                // A fine topic with no fine owed is hidden from the topic list: its opener waits too (spec-faction-5).
                if (!shunned && !ShunnedRules.ShowsWhenNotShunned(opener.topic, npc, wsm.Factions)) continue;
                if (!RaiseDialogueRequest(opener.topic, thenTopics: true)) return false;
                if (CursorManager.IsLocked)
                {
                    GameLog.Info(TAG, $"{gameObject.name}: opener '{opener.topic.name}' not shown (dialogue didn't open) — kept for later");
                    return false; // let the normal topic list try
                }
                wsm.SetFact(opener.played, true);
                GameLog.Info(TAG, $"{gameObject.name} opens with '{opener.topic.name}' ({opener.condition.name})");
                return true;
            }
            return false;
        }

        /// <summary>
        /// This NPC saw the player steal its goods (its chase over that theft just ended, however it ended): every
        /// <see cref="NpcTalkOpener.cancelWhenWitnessed"/> opener whose condition is already true is marked played, so it
        /// never brings the theft up later as if it didn't know who did it. A delayed (<see cref="ElapsedFact"/>) condition
        /// is checked without its delay: the theft just happened.
        /// </summary>
        public void MarkWitnessedOpenersPlayed()
        {
            WorldStateManager wsm = WorldStateManager.Instance;
            if (wsm == null) return;
            foreach (NpcTalkOpener opener in _talkOpeners)
            {
                if (opener == null || !opener.IsComplete) continue;
                Fact undelayed = ElapsedFact.WithoutDelay(opener.condition);
                if (undelayed == null) continue; // ElapsedFact without a source: never pending either
                if (!TalkOpenerRules.CancelsOnWitness(true, opener.cancelWhenWitnessed, wsm.GetFact(undelayed),
                        wsm.GetFact(opener.played))) continue;
                wsm.SetFact(opener.played, true);
                GameLog.Info(TAG, $"{gameObject.name}: saw the thief — opener '{opener.topic.name}' cancelled");
            }
        }

        /// <summary>
        /// NPC-initiated topic (e.g. a toll collector stopping the player): opens the dialogue straight into
        /// <paramref name="startNode"/>, with this NPC's memories / graph / inventory as context. False when it can't be
        /// raised (no data, down, no channel). The caller checks the dialogue actually opened (cursor unlocked).
        /// <paramref name="thenTopics"/>: the chain's end shows this NPC's normal topic list (the player leaves with
        /// Farewell) instead of closing the dialogue.
        /// </summary>
        public bool RequestForcedTopic(StartDialogueNode startNode, bool thenTopics = false)
        {
            if (Data == null || startNode == null || IsDown) return false;
            return RaiseDialogueRequest(startNode, thenTopics);
        }

        /// <summary>
        /// Like <see cref="RequestForcedTopic(StartDialogueNode, bool)"/>, but shows <paramref name="openingLine"/> first
        /// (e.g. a random scold bark), then the topic's chain. The chain's end closes the dialogue.
        /// </summary>
        public bool RequestForcedTopic(StartDialogueNode startNode, SpokenLine openingLine)
        {
            if (Data == null || startNode == null || IsDown) return false;
            return RaiseDialogueRequest(startNode, false, openingLine);
        }

        /// <summary>
        /// Closes the dialogue this NPC opened (forced topic or the player's "Talk"), e.g. an encounter aborted mid-talk or
        /// a scripted sequence interrupted. No effect when no dialogue is open or another NPC's is.
        /// </summary>
        public void RequestDialogueClose()
        {
            if (_onDialogueCloseRequested == null)
            {
                if (!_closeEventWarned)
                {
                    _closeEventWarned = true;
                    // May run on a destroyed NPC during a region unload, where name / gameObject throw.
                    string who = this != null ? name : "a destroyed NPC";
                    GameLog.Warn(TAG, $"No dialogue close event assigned on {who} — its dialogue can't be closed from AI");
                }
                return;
            }
            _onDialogueCloseRequested.Raise(this);
        }

        private bool RaiseDialogueRequest(StartDialogueNode forcedStartNode, bool thenTopics = false, SpokenLine openingLine = default)
        {
            if (_onDialogueRequested == null)
            {
                GameLog.Warn(TAG, $"No dialogue event assigned on {gameObject.name} — cannot open dialogue");
                return false;
            }
            var memComponent   = GetComponent<NPCMemoryComponent>();
            var graphComponent = GetComponent<NPCDialogueGraphComponent>();
            var invComponent   = GetComponent<InventorySystem>();
            var goldComponent  = GetComponent<GoldSystem>();
            bool cursorWasLocked = CursorManager.IsLocked; // unlocked = a dialogue (or screen) is already open

            _onDialogueRequested.Raise(new NPCDialogueRequestData
            {
                npcName         = Data.entityName,
                memories        = memComponent,
                graph           = graphComponent,
                npcInventory    = invComponent,
                npcGoldSystem   = goldComponent,
                forcedStartNode = forcedStartNode,
                forcedTopicThenTopics = thenTopics,
                forcedLine      = forcedStartNode != null ? openingLine : default,
                requester       = this,
                npcEntity       = Data as NPCEntity,
                speaker         = _brain != null ? _brain.SpeechSource : transform,
            });
            if (cursorWasLocked && !CursorManager.IsLocked) MarkMet();
            return true;
        }

        // Glossary (spec-glossary-tab): the NPC counts as met once a conversation with it really opened. DialogueSystem
        // unlocks the cursor synchronously when it opens and ignores a request while another dialogue is open, so "locked
        // before the request, unlocked after" means this request opened it (a refused one leaves the cursor as it was).
        private void MarkMet()
        {
            WorldFact met = (Data as NPCEntity)?.MetFact;
            WorldStateManager wsm = WorldStateManager.Instance;
            if (met == null || wsm == null || wsm.GetFact(met)) return;
            wsm.SetFact(met, true);
            GameLog.Info(TAG, $"{gameObject.name}: met ({met.name})");
        }
    }
}
