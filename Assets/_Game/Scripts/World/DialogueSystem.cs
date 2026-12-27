using Game.AI;
using Game.Core;
using Game.Dialogue;
using Game.Economy;
using Game.Factions;
using Game.Inventory;
using Game.NPC;
using Game.Player;
using Game.Progression;
using Game.Quest;
using Game.UI;
using UnityEngine;

namespace Game.World
{
    public class DialogueSystem : MonoBehaviour
    {
        private const string TAG = "[Dialogue]";

        [SerializeField] private GameEventSO_NPCDialogueRequest _onDialogueRequested;
        [SerializeField] private DialogueUI _dialogueUI;
        [SerializeField] private PlayerStateManager _playerStateManager;
        [SerializeField] private PlayerStats _playerStats;
        [SerializeField] private GoldSystem _goldSystem;
        [SerializeField] private LearningPointSystem _lpSystem;
        [SerializeField] private PlayerSkills _playerSkills;
        [Tooltip("Holds the default stat training curve, used by stat teach choices with no override.")]
        [SerializeField] private ProgressionConfigSO _progressionConfig;
        [SerializeField] private NPCTradeUI _tradeUI;
        [Tooltip("Give window opened by a ChoiceOption.requiredCategory choice (the player picks the item to hand over).")]
        [SerializeField] private GiveItemUI _giveItemUI;
        [Tooltip("The player's inventory: a ChoiceOption.requiredItem is taken from it.")]
        [SerializeField] private InventorySystem _playerInventory;
        [Tooltip("The player's equipment: a worn ChoiceOption.requiredItem counts as held and is unequipped on hand-over. " +
                 "Null = only the bag counts.")]
        [SerializeField] private EquipmentSystem _playerEquipment;
        [Tooltip("Coin item added to the NPC's inventory when the player pays a ChoiceOption.goldCost (Item_Gold).")]
        [SerializeField] private ItemSO _goldItem;
        [Tooltip("Raised when a picked ChoiceOption carries a DialogueSignalSO (OnDialogueSignal).")]
        [SerializeField] private GameEventSO_DialogueSignal _onDialogueSignal;
        [Tooltip("Player knocked out (OnPlayerKnockedOut): an open dialogue closes.")]
        [SerializeField] private GameEventSO_Void _onPlayerKnockedOut;
        [Tooltip("An NPC asks to close the dialogue it opened (OnDialogueCloseRequested): closes only that NPC's dialogue.")]
        [SerializeField] private GameEventSO_DialogueCloseRequest _onDialogueCloseRequested;
        [Tooltip("\"Received: …\" toast raised when a daily ration topic gives the player its item (OnRewardItemReceived). Null = no toast.")]
        [SerializeField] private GameEventSO_String _onItemReceived;

        [Header("Voice (spec-npc-voice-system)")]
        [Tooltip("Voiced lines (scolds, brush-offs, theft return) are raised here: OnSpeechRequested. Null = silent dialogue.")]
        [SerializeField] private GameEventSO_SpeechRequest _onSpeechRequested;
        [Tooltip("Stops barks when a dialogue opens and a line's voice when it is advanced or closed: OnSpeechCut.")]
        [SerializeField] private GameEventSO_SpeechCut _onSpeechCut;
        [Tooltip("A player killed in mid-dialogue closes it (OnPlayerDied), or the line and the barks' silence would go on.")]
        [SerializeField] private GameEventSO_Void _onPlayerDied;

        [Header("Staging (spec-dialogue-staging-camera-and-facing)")]
        [Tooltip("Framing and turn speeds, published with the speaker in DialogueStage. Null = no dialogue camera.")]
        [SerializeField] private DialogueStagingConfigSO _stagingConfig;

        public bool IsOpen { get; private set; }

        /// <summary>The NPC speaking in the open dialogue; null when closed (read by the playtest note recorder).</summary>
        public string CurrentNpcName => IsOpen ? _currentNPCName : null;

        private SpokenLine _openingLine; // what _openingLineNode says, with the identity its voice clips follow
        private TextDialogueNode _openingLineNode; // runtime node for NPCDialogueRequestData.forcedLine + forcedStartNode

        /// <summary>True while the Give window of a category choice is open over the dialogue (DialogueUI ignores input).</summary>
        public bool IsGiveWindowOpen => _giveItemUI != null && _giveItemUI.IsOpen;

        /// <summary>Give window open, or closed this frame (its Escape must not also close the dialogue).</summary>
        public bool IsGiveWindowOpenOrJustClosed => _giveItemUI != null && _giveItemUI.IsOpenOrJustClosed;

        private NPCMemoryComponent _currentNPCMemory;
        private NPCDialogueGraphComponent _currentGraph;
        private InventorySystem _currentNPCInventory;
        private GoldSystem _currentNPCGoldSystem;
        private StartDialogueNode _currentStartNode;
        private string _currentNPCName;
        private NPCPresence _currentRequester; // the NPC whose request opened this dialogue (null: forced line, none)
        private Transform _currentSpeaker;     // where the NPC's voice comes from
        private NPCEntity _currentNpcEntity;   // its factions decide whether it shuns the player (read live)
        private bool _lineWithoutTopic;        // a brush-off line is shown outside any topic: its end records nothing
        private int _brushOffLastIndex = -1;
        private PlayerHealth _playerHealth;    // a hit ends the conversation
        private bool _staging;                 // a conversation is staged (dialogue, or the trade window opened from it)
        private bool _stagedTrade;             // ... and it is the trade window
        private bool _stageHadSpeaker;
        private Transform _stageSpeaker;       // kept through the trade, unlike _currentSpeaker
        private EntityBrain _stageBrain;
        private EntityHealth _stageHealth;
        private uint _stageDamageRevision;
        private readonly System.Collections.Generic.HashSet<DialogueNode> _warnedNoId = new();
        private readonly System.Collections.Generic.HashSet<DailyRationDialogueNode> _warnedNoWakeHour = new();

        private void Awake()
        {
            _playerHealth = GetComponent<PlayerHealth>();
            if (_playerHealth == null) GameLog.Warn(TAG, "PlayerHealth not found — a hit won't close the dialogue");
            if (_stagingConfig == null) GameLog.Warn(TAG, "No DialogueStagingConfig assigned — no dialogue camera");
        }

        private void OnEnable()
        {
            if (_onDialogueRequested == null)
            {
                GameLog.Warn(TAG, "No dialogue event assigned — DialogueSystem will not respond to NPC interactions");
                return;
            }
            _onDialogueRequested.AddListener(HandleDialogueRequested);
            if (_onPlayerKnockedOut != null) _onPlayerKnockedOut.AddListener(HandlePlayerDown);
            if (_onPlayerDied != null) _onPlayerDied.AddListener(HandlePlayerDied);
            if (_onDialogueCloseRequested != null) _onDialogueCloseRequested.AddListener(HandleDialogueCloseRequested);
            else GameLog.Warn(TAG, "OnDialogueCloseRequested not assigned — NPCs can't close the dialogue they opened");
        }

        private void OnDisable()
        {
            EndStage();
            if (_onPlayerKnockedOut != null) _onPlayerKnockedOut.RemoveListener(HandlePlayerDown);
            if (_onPlayerDied != null) _onPlayerDied.RemoveListener(HandlePlayerDied);
            if (_onDialogueCloseRequested != null) _onDialogueCloseRequested.RemoveListener(HandleDialogueCloseRequested);
            if (_onDialogueRequested == null) return;
            _onDialogueRequested.RemoveListener(HandleDialogueRequested);
        }

        private void HandlePlayerDown(bool _)
        {
            if (!IsOpen) return;
            GameLog.Info(TAG, "Player knocked out or killed — closing the dialogue");
            Close();
        }

        // Death also ends a trade opened from a dialogue, and the view cuts back to the falling player instead of blending.
        private void HandlePlayerDied(bool _)
        {
            bool staged = _staging;
            HandlePlayerDown(_);
            if (_stagedTrade) CloseStagedTrade();
            if (staged) DialogueStage.End(cut: true);
        }

        // ── Staging ───────────────────────────────────────────────────────────

        // Re-evaluated every frame: whatever ended the conversation, nothing stays staged.
        private void Update()
        {
            if (!_staging) return;
            if (!DialogueStageRules.ShouldStage(IsOpen, _stagedTrade, _tradeUI != null && _tradeUI.IsOpen))
            {
                EndStage();
                return;
            }
            bool present = _stageSpeaker != null && _stageSpeaker.gameObject.activeInHierarchy;
            bool down = _stageHealth != null && (_stageHealth.IsDead || _stageHealth.IsUnconscious);
            bool fighting = _stageBrain != null && _stageBrain.IsInCombat;
            if (!DialogueStageRules.IsInterrupted(_stageHadSpeaker, present, down, fighting, _stageDamageRevision,
                    CurrentDamageRevision())) return;

            GameLog.Info(TAG, "Conversation interrupted (hit, fight, or the speaker is gone) — closing it");
            if (_stagedTrade) CloseStagedTrade();
            else Close();
        }

        private uint CurrentDamageRevision() => _playerHealth != null ? _playerHealth.DamageRevision : 0u;

        private void BeginStage(Transform speaker, bool trade)
        {
            _staging = true;
            _stagedTrade = trade;
            _stageSpeaker = speaker;
            _stageHadSpeaker = speaker != null;
            _stageBrain = _stageHadSpeaker ? speaker.GetComponentInParent<EntityBrain>() : null;
            _stageHealth = _stageHadSpeaker ? speaker.GetComponentInParent<EntityHealth>() : null;
            _stageDamageRevision = CurrentDamageRevision();
            DialogueStage.Begin(speaker, _stagingConfig);
        }

        private void EndStage()
        {
            if (!_staging) return;
            _staging = false;
            _stagedTrade = false;
            _stageSpeaker = null;
            _stageBrain = null;
            _stageHealth = null;
            DialogueStage.End();
        }

        private void CloseStagedTrade()
        {
            EndStage(); // first: the window's Close() may call back into Close()
            if (_tradeUI != null && _tradeUI.IsOpen) _tradeUI.Close();
        }

        private void HandleDialogueCloseRequested(NPCPresence requester)
        {
            if (!ShouldCloseFor(IsOpen, _currentRequester, requester))
            {
                if (IsOpen) GameLog.Info(TAG, "Dialogue close request ignored — the open dialogue belongs to another NPC");
                return;
            }
            GameLog.Info(TAG, $"{_currentNPCName} closes the dialogue");
            Close();
        }

        /// <summary>
        /// A close request applies only to the dialogue its requester opened. Reference identity, not Unity's ==: during a
        /// region unload the requester may already be destroyed, and Unity treats two destroyed objects as equal.
        /// </summary>
        public static bool ShouldCloseFor(bool isOpen, object current, object requester) =>
            isOpen && current != null && ReferenceEquals(current, requester);

        private void HandleDialogueRequested(NPCDialogueRequestData data)
        {
            if (_dialogueUI == null)
            {
                GameLog.Error(TAG, "DialogueUI not assigned — cannot open dialogue");
                return;
            }

            if (IsOpen)
            {
                GameLog.Warn(TAG, $"Dialogue request from {data.npcName} ignored — a dialogue is already open");
                return;
            }

            // NPC-initiated (e.g. a witness scolding a thief): one line, no topics, the player closes it.
            // With a forced start node too, the line instead opens that topic (see below).
            if (data.forcedLine.HasText && data.forcedStartNode == null)
            {
                _currentNPCMemory = null;
                _currentGraph = null;
                _currentNPCInventory = null;
                _currentNPCGoldSystem = null;
                _currentStartNode = null;
                _currentRequester = null;
                _dialogueUI.OpenLine(data.npcName, data.forcedLine.Text);
                EnterDialogue(data.speaker);
                SpeakLine(data.forcedLine, data.npcEntity, data.speaker);
                GameLog.Info(TAG, $"{data.npcName} confronts the player");
                return;
            }

            _currentNPCMemory = data.memories;
            _currentGraph = data.graph;
            _currentNPCInventory = data.npcInventory;
            _currentNPCGoldSystem = data.npcGoldSystem;
            _currentNPCName = data.npcName;
            _currentRequester = data.requester;
            _currentNpcEntity = data.npcEntity;
            _currentSpeaker = data.speaker;
            _lineWithoutTopic = false;

            // NPC-initiated topic (e.g. a toll collector stopping the player): straight into the chain, no topic list.
            if (data.forcedStartNode != null)
            {
                if (data.forcedStartNode.nextNode == null)
                {
                    GameLog.Warn(TAG, $"Forced topic '{data.forcedStartNode.name}' from {data.npcName} has no nextNode — ignored");
                    ClearContext();
                    return;
                }
                _dialogueUI.OpenForcedTopic(data.npcName, data.forcedTopicThenTopics);
                EnterDialogue(data.speaker);
                GameLog.Info(TAG, $"{data.npcName} forces topic '{data.forcedStartNode.name}' on the player");
                // A daily ration must go through its checks: its opening line is dropped.
                if (!data.forcedLine.HasText || data.forcedStartNode is DailyRationDialogueNode)
                {
                    StartTopic(data.forcedStartNode);
                    return;
                }
                // Opening line (e.g. a random scold bark) shown before the topic's chain.
                _currentStartNode = data.forcedStartNode;
                MarkSeen(data.forcedStartNode, data.forcedStartNode.Id);
                AdvanceToNode(GetOpeningLineNode(data.forcedLine, data.forcedStartNode.nextNode));
                return;
            }

            // Shunned: only the kept topics, after a brush-off line (spec-faction-4-shunned-behavior).
            StartDialogueNode[] startNodes = GetCurrentStartNodes();
            Game.Factions.FactionSO shunning = CurrentShunningFaction();
            if (shunning != null)
            {
                OpenBrushOff(data, shunning, startNodes);
                return;
            }

            _dialogueUI.Open(data.npcName, startNodes);
            EnterDialogue(data.speaker);
            GameLog.Info(TAG, $"Opened dialogue with {data.npcName} — {startNodes.Length} topic(s) available");
        }

        // Every way a dialogue opens: the player is in dialogue, the cursor is free, barks go quiet, the talk is staged.
        private void EnterDialogue(Transform speaker)
        {
            IsOpen = true;
            BeginStage(speaker, false);
            if (_playerStateManager != null)
                _playerStateManager.SetInDialogue(true);
            CursorManager.Unlock();
            if (_onSpeechCut != null) _onSpeechCut.Raise(new SpeechCut(SpeechCutKind.DialogueOpened));
        }

        // The window shows the text; the speaking NPC gestures from DialogueStage (voiced or not); NpcVoicePlayer plays the
        // line in the NPC's voice (nothing for an unvoiced line).
        private void SpeakLine(SpokenLine line, NPCEntity npc, Transform speaker)
        {
            if (line.HasText) DialogueStage.SayLine(DialogueMoodRules.Resolve(line.Mood, line.Delivery));
            else DialogueStage.ClearLine(); // a choice without a text: nobody speaks
            if (_onSpeechRequested == null || !line.IsVoiced || speaker == null) return;
            _onSpeechRequested.Raise(new SpeechRequest { speaker = speaker, npc = npc, line = line, dialogue = true });
        }

        // The line on screen is over: the next one, or the topic list.
        private void EndLine()
        {
            DialogueStage.ClearLine();
            if (_onSpeechCut != null) _onSpeechCut.Raise(new SpeechCut(SpeechCutKind.DialogueLine));
        }

        /// <summary>
        /// Advances dialogue to the given node. null = close dialogue.
        /// Called by DialogueUI buttons (start topic, text advance, choice selection).
        /// </summary>
        public void AdvanceToNode(DialogueNode node)
        {
            if (node == null)
            {
                Close();
                return;
            }

            EndLine();
            SpeakLine(ReferenceEquals(node, _openingLineNode) ? _openingLine : node.Spoken, _currentNpcEntity, _currentSpeaker);

            switch (node)
            {
                case TextDialogueNode textNode:
                    _dialogueUI.ShowTextNode(textNode);
                    break;

                case ShopDialogueNode shopNode:
                    Game.Factions.FactionSO shunningTrader = CurrentShunningFaction();
                    if (shunningTrader != null)
                    {
                        // No trade while shunned: the brush-off line ends the topic as the trade would have (its
                        // dialogueFact is still recorded, so quest progress through it never stalls), then the topic list.
                        GameLog.Info(TAG, $"{_currentNPCName} refuses to trade — the player is shunned by {shunningTrader.name}");
                        AdvanceToNode(GetOpeningLineNode(
                            ShunnedRules.BrushOffLine(_currentNpcEntity, shunningTrader, ref _brushOffLastIndex), null));
                    }
                    else if (_currentNPCInventory == null)
                    {
                        GameLog.Warn(TAG, "ShopDialogueNode reached but NPC has no InventorySystem — treating as regular text");
                        _dialogueUI.ShowTextNode(shopNode);
                    }
                    else
                    {
                        _dialogueUI.ShowShopNode(shopNode, () =>
                        {
                            InventorySystem inv = _currentNPCInventory;
                            GoldSystem npcGold = _currentNPCGoldSystem;
                            string npcName = _currentNPCName; // Close() may clear it
                            Transform speaker = _stageSpeaker;
                            Close();
                            if (_tradeUI == null) return;
                            _tradeUI.Open(inv, npcGold, npcName);
                            BeginStage(speaker, true); // same frame: the staging holds through the trade
                        });
                    }
                    break;

                case ChoiceDialogueNode choiceNode:
                    ChoiceOption[] availableChoices = _currentGraph != null
                        ? _currentGraph.GetAvailableChoices(choiceNode, _currentNPCMemory)
                        : choiceNode.choices ?? System.Array.Empty<ChoiceOption>();
                    _dialogueUI.ShowChoiceNode(choiceNode, FilterMissingGoodsChoices(availableChoices));
                    break;

                case TeachChoiceDialogueNode teachNode:
                    TeachChoiceOption[] availableTeachChoices = _currentGraph != null
                        ? _currentGraph.GetAvailableTeachChoices(teachNode, _currentNPCMemory)
                        : teachNode.choices ?? System.Array.Empty<TeachChoiceOption>();
                    availableTeachChoices = FilterLearnedSkillChoices(availableTeachChoices);
                    _dialogueUI.ShowTeachChoiceNode(teachNode, availableTeachChoices);
                    break;

                case StartDialogueNode _:
                    // Author error: StartDialogueNode should not appear mid-chain
                    GameLog.Warn(TAG, $"StartDialogueNode '{node.name}' referenced mid-chain — closing dialogue");
                    Close();
                    break;

                default:
                    GameLog.Warn(TAG, $"Unknown node type '{node.GetType().Name}' — closing dialogue");
                    Close();
                    break;
            }
        }

        /// <summary>
        /// Called by DialogueUI when the player selects a topic.
        /// Tracks the active start node for played-state recording, then advances.
        /// </summary>
        public void StartTopic(StartDialogueNode startNode)
        {
            _currentStartNode = startNode;
            _lineWithoutTopic = false;
            if (startNode == null) return;
            // A daily ration is a service the player comes back for: never marked seen, so never dimmed / sorted down.
            if (!(startNode is DailyRationDialogueNode))
                MarkSeen(startNode, startNode.Id);
            if (startNode.nextNode == null)
            {
                GameLog.Warn(TAG, $"StartDialogueNode '{startNode.name}' has no nextNode — cannot start topic");
                return;
            }
            if (startNode is DailyRationDialogueNode ration)
            {
                StartRationTopic(ration);
                return;
            }
            AdvanceToNode(startNode.nextNode);
        }

        /// <summary>Topic row text: the node text, plus " (N left)" for a daily ration.</summary>
        public string TopicLabel(StartDialogueNode node)
        {
            if (node == null) return string.Empty;
            if (node is DailyRationDialogueNode ration && WorldStateManager.Instance != null)
                return DailyRationRules.Label(node.text, RationsLeft(ration));
            return node.text;
        }

        // ── Daily ration ──────────────────────────────────────────────────────

        // Refused (an NPC line, nothing given) while the NPC should be asleep or none are left; else one item to the
        // player and the normal chain. A refusal line ends on the topic list.
        private void StartRationTopic(DailyRationDialogueNode ration)
        {
            WorldStateManager world = WorldStateManager.Instance;
            if (world == null || string.IsNullOrEmpty(ration.Id))
            {
                GameLog.Warn(TAG, world == null
                    ? $"No WorldStateManager — daily ration '{ration.name}' can't be counted, nothing given"
                    : $"Daily ration '{ration.name}' has no id (reimport / validate the asset) — nothing given");
                _currentStartNode = null;
                _dialogueUI.RestoreTopics();
                return;
            }
            if (IsRequesterInSleepBlock())
            {
                AdvanceToNode(GetOpeningLineNode(SpokenLine.Unvoiced(ration.notNowLine), null));
                return;
            }
            if (RationsLeft(ration) <= 0)
            {
                AdvanceToNode(GetOpeningLineNode(SpokenLine.Unvoiced(ration.noneLeftLine), null));
                return;
            }
            if (ration.item == null || _playerInventory == null)
            {
                GameLog.Warn(TAG, $"Daily ration '{ration.name}': no item or no player inventory — nothing given");
                _currentStartNode = null;
                _dialogueUI.RestoreTopics();
                return;
            }
            if (!_playerInventory.AddItem(ration.item))
            {
                GameLog.Warn(TAG, $"Daily ration '{ration.name}': {ration.item.itemName} refused by the player's inventory — nothing counted");
                AdvanceToNode(GetOpeningLineNode(SpokenLine.Unvoiced(ration.inventoryFullLine), null));
                return;
            }
            world.TakeDailyRation(ration.Id, WakeHourFor(ration));
            _onItemReceived?.Raise(PlayerRewardSO.FormatItemReceived(ration.item.itemName, 1));
            GameLog.Info(TAG, $"{_currentNPCName} gave the daily ration {ration.item.itemName} ({RationsLeft(ration)} left)");
            AdvanceToNode(ration.nextNode);
        }

        private int RationsLeft(DailyRationDialogueNode ration) =>
            WorldStateManager.Instance != null
                ? WorldStateManager.Instance.GetDailyRationRemaining(ration.Id, ration.perDay, WakeHourFor(ration))
                : 0;

        // The NPC is in its Sleep block yet talking: the player woke it up (a sleeper offers "Wake", not "Talk").
        private bool IsRequesterInSleepBlock()
        {
            // A story sequence owns a suspended NPC: its last block may be stale.
            NpcRoutine routine = RequesterRoutine();
            return routine != null && !routine.IsSuspended && routine.CurrentActivity == NpcActivity.Sleep;
        }

        // The ration day starts when the NPC gets up (end of its Sleep block). No routine / Sleep block → midnight, warned once.
        private int WakeHourFor(DailyRationDialogueNode ration)
        {
            NpcRoutine routine = RequesterRoutine();
            if (routine != null && routine.TryGetWakeHour(out int hour)) return hour;
            if (_warnedNoWakeHour.Add(ration))
                GameLog.Warn(TAG, $"Daily ration '{ration.name}': {_currentNPCName} has no NpcRoutine with a timed Sleep block — the ration resets at midnight");
            return 0;
        }

        private NpcRoutine RequesterRoutine()
        {
            if (_currentRequester == null) return null;
            NpcRoutine routine = _currentRequester.GetComponentInParent<NpcRoutine>();
            return routine != null ? routine : _currentRequester.GetComponentInChildren<NpcRoutine>();
        }

        /// <summary>
        /// Called by DialogueUI when a dialogue chain reaches its end node (nextNode == null).
        /// If the active topic is non-repeatable, records it as played in WorldStateManager.
        /// Always clears the active start node reference.
        /// </summary>
        public void NotifyTopicCompleted()
        {
            EndLine(); // back to the topic list
            if (_currentStartNode == null && _lineWithoutTopic)
            {
                _lineWithoutTopic = false; // a brush-off line ended: no topic to record
                return;
            }
            if (_currentStartNode == null)
            {
                GameLog.Warn(TAG, "NotifyTopicCompleted called but no active start node — played state not recorded");
                return;
            }
            
            if (_currentStartNode.dialogueFact == null || _currentStartNode is DailyRationDialogueNode)
            {
                // Repeatable topic (no fact to record; a daily ration always is) — nothing to do.
            }
            else if (WorldStateManager.Instance != null)
            {
                WorldStateManager.Instance.SetDialoguePlayed(_currentStartNode.dialogueFact);
                GameLog.Info(TAG, $"Dialogue topic '{_currentStartNode.name}' marked as played");
            }
            else
            {
                GameLog.Warn(TAG, $"WorldStateManager unavailable — dialogue topic '{_currentStartNode.name}' played state not recorded");
            }
            
            _currentStartNode = null;
        }

        /// <summary>
        /// Called by DialogueUI when the player selects a regular choice option.
        /// Marks the choice seen, records its dialogueFact and extraFacts as played (if assigned), then advances the chain
        /// (no next node: the topic ends, or the dialogue closes when <see cref="ChoiceOption.closesDialogue"/> is on).
        /// <paramref name="node"/> = the choice node that offered it (null = not tracked as seen).
        /// </summary>
        /// <returns>False when the choice wasn't applied (null, its gold cost could not be paid or its required item
        /// is missing).</returns>
        public bool SelectChoice(ChoiceOption choice, ChoiceDialogueNode node = null)
        {
            if (choice == null) return false;
            // Faction acts first: a refused act list applies nothing of the choice (no item, gold, fact or signal).
            if (!CanApplyFactionActs(choice))
            {
                GameLog.Warn(TAG, $"Choice '{choice.text}': its faction acts would be refused — nothing applied");
                return false;
            }
            if (choice.requiredItem == null && choice.requiredCategory != GiveItemCategory.None)
                return OpenGiveWindow(choice, node);
            // Item first: a missing item must not cost the player gold.
            if (choice.requiredItem != null && !HasChoiceItem(choice.requiredItem, choice.RequiredCount))
            {
                GameLog.Warn(TAG, $"Choice '{choice.text}' needs {choice.RequiredCount}x {choice.requiredItem.itemName} — the player doesn't have it");
                return false;
            }
            // Gold checked before a worn item is unequipped: a refused choice leaves the equipment alone. The cost includes
            // the fines of PayFine acts, read now: ApplyChoice runs the acts afterwards, which resets the unpaid count.
            int gold = EffectiveGoldCost(choice);
            if (!CanAffordGold(gold)) return false;
            if (choice.requiredItem != null && !HandOverChoiceItem(choice)) return false;
            // Item before gold (as CompleteGiveChoice): a failed hand-over must not cost the player gold. PayChoiceGold
            // can't fail after CanAffordGold.
            if (gold > 0) PayChoiceGold(gold);
            return ApplyChoice(choice, node);
        }

        /// <summary>
        /// Called by the Give window when the player confirms <paramref name="item"/> for a category choice: re-checks the
        /// item, pays the gold, moves one unit to the NPC's inventory, then applies the choice (seen, facts, signal, next
        /// node). A choice that ends the chain returns the dialogue to its topic list, or closes it (closesDialogue).
        /// </summary>
        /// <returns>False when the dialogue was closed meanwhile or the item can no longer be given.</returns>
        public bool CompleteGiveChoice(ChoiceOption choice, ChoiceDialogueNode node, ItemSO item)
        {
            if (!IsOpen || choice == null) return false;
            if (!GiveItemRules.Matches(item, choice.requiredCategory) || _playerInventory == null
                || _playerInventory.CountOf(item) <= 0)
            {
                string itemName = item != null ? item.itemName : "null";
                GameLog.Warn(TAG, $"Choice '{choice.text}': {itemName} can't be given for {choice.requiredCategory}");
                return false;
            }
            if (!CanApplyFactionActs(choice)) return false;
            int gold = EffectiveGoldCost(choice);
            if (!CanAffordGold(gold)) return false;
            // Item before gold: a failed hand-over must not cost the player gold (PayChoiceGold can't fail after the check).
            if (!GiveItemToNpc(item)) return false;
            if (gold > 0) PayChoiceGold(gold);
            if (!ApplyChoice(choice, node)) return false;
            if (choice.nextNode == null && IsOpen && _dialogueUI != null)
                _dialogueUI.RestoreTopics();
            return true;
        }

        // Category choice: nothing is applied yet, the Give window calls CompleteGiveChoice on Give. Returns false so
        // DialogueUI doesn't treat the choice as done.
        private bool OpenGiveWindow(ChoiceOption choice, ChoiceDialogueNode node)
        {
            if (!HasChoiceCategory(choice.requiredCategory))
            {
                GameLog.Warn(TAG, $"Choice '{choice.text}' needs a {choice.requiredCategory} item — the player has none");
                return false;
            }
            if (!CanAffordGold(EffectiveGoldCost(choice))) return false;
            if (_giveItemUI == null)
            {
                GameLog.Error(TAG, $"Choice '{choice.text}' needs the Give window but _giveItemUI is not assigned — choice refused");
                return false;
            }
            _giveItemUI.Open(_currentNPCName, choice.requiredCategory, _playerInventory,
                item => CompleteGiveChoice(choice, node, item));
            return false;
        }

        // Shared tail of a picked choice: seen state, dialogueFact, extraFacts, signal, then the next node (or topic completion, then
        // the close of a closesDialogue choice).
        private bool ApplyChoice(ChoiceOption choice, ChoiceDialogueNode node)
        {
            // Checked by every entry point just before (same frame); acts first, so facts and quests reading the faction
            // state see it already changed.
            // The item / gold hand-over ran in between: if something it triggered made the acts refusable, the rest of the
            // choice (seen, facts, signal, next node) is not applied either.
            if (choice.HasFactionActs)
            {
                string actReason = "no WorldStateManager";
                if (WorldStateManager.Instance == null
                    || !WorldStateManager.Instance.Factions.TryApply(choice.factionActs, out actReason))
                {
                    GameLog.Warn(TAG, $"Choice '{choice.text}': faction acts refused after the check — choice not applied ({actReason})");
                    return false;
                }
            }

            if (node != null)
                MarkSeen(node, node.ChoiceSeenId(choice));

            if (choice.dialogueFact && WorldStateManager.Instance != null)
            {
                WorldStateManager.Instance.SetDialoguePlayed(choice.dialogueFact);
                GameLog.Info(TAG, $"Choice '{choice.text}' marked as played via fact '{choice.dialogueFact}'");
            }

            RecordExtraFacts(choice);

            if (choice.signal != null)
            {
                if (_onDialogueSignal != null)
                    _onDialogueSignal.Raise(new DialogueSignalData { signal = choice.signal, npcName = _currentNPCName });
                else
                    GameLog.Warn(TAG, $"Choice '{choice.text}' carries signal '{choice.signal.name}' but _onDialogueSignal is not assigned");
            }

            if (choice.nextNode != null)
                AdvanceToNode(choice.nextNode);
            else
            {
                NotifyTopicCompleted();
                // ChoiceOption.closesDialogue: the conversation ends here instead of returning to the topic list (the
                // arena fight starts only once the dialogue is closed).
                if (choice.EndsConversation && IsOpen) Close();
            }
            return true;
        }

        // ChoiceOption.extraFacts: more facts the same answer establishes. An empty / Missing slot is skipped with a warning;
        // a repeat of dialogueFact or of an earlier slot is skipped silently (it would only be written twice).
        private void RecordExtraFacts(ChoiceOption choice)
        {
            if (choice.extraFacts == null || choice.extraFacts.Length == 0) return;
            if (WorldStateManager.Instance == null)
            {
                GameLog.Warn(TAG, $"WorldStateManager unavailable — choice '{choice.text}' extra facts not recorded");
                return;
            }
            for (int i = 0; i < choice.extraFacts.Length; i++)
            {
                var fact = choice.extraFacts[i];
                if (fact == null)
                {
                    GameLog.Warn(TAG, $"Choice '{choice.text}' has an empty extra fact slot — skipped");
                    continue;
                }
                if (fact == choice.dialogueFact || System.Array.IndexOf(choice.extraFacts, fact) < i) continue;
                WorldStateManager.Instance.SetDialoguePlayed(fact);
                GameLog.Info(TAG, $"Choice '{choice.text}' also records fact '{fact}'");
            }
        }

        /// <summary>True when the player holds at least one item of <paramref name="category"/> (a ChoiceOption.requiredCategory).</summary>
        public bool HasChoiceCategory(GiveItemCategory category)
        {
            if (category == GiveItemCategory.None) return true;
            if (_playerInventory == null) return false;
            foreach (var slot in _playerInventory.Items)
                if (GiveItemRules.Matches(slot.Item, category)) return true;
            return false;
        }

        /// <summary>True when the player holds what <paramref name="choice"/> hands over: its requiredItem, else its category.</summary>
        public bool HasChoiceGoods(ChoiceOption choice)
        {
            if (choice == null) return false;
            if (choice.requiredItem != null) return HasChoiceItem(choice.requiredItem, choice.RequiredCount);
            return HasChoiceCategory(choice.requiredCategory);
        }

        // ChoiceOption.hideWhenMissing: the row disappears while the player doesn't hold its item / category.
        private ChoiceOption[] FilterMissingGoodsChoices(ChoiceOption[] choices)
        {
            if (choices == null) return System.Array.Empty<ChoiceOption>();
            var kept = new System.Collections.Generic.List<ChoiceOption>(choices.Length);
            foreach (var c in choices)
                if (c != null && !(c.hideWhenMissing && !HasChoiceGoods(c))) kept.Add(c);
            return kept.Count == choices.Length ? choices : kept.ToArray();
        }

        // A category choice's item goes to the NPC (lootable back), unlike requiredItem which is consumed.
        private bool GiveItemToNpc(ItemSO item)
        {
            if (!_playerInventory.TryConsume(item))
            {
                GameLog.Warn(TAG, $"{item.itemName} couldn't be taken from the player");
                return false;
            }
            if (_currentNPCInventory == null)
                GameLog.Warn(TAG, $"{_currentNPCName} has no InventorySystem — {item.itemName} is consumed");
            else if (!_currentNPCInventory.AddItem(item))
            {
                _playerInventory.ReturnItem(item); // the NPC can't take it: give it back, nothing applied
                GameLog.Warn(TAG, $"{_currentNPCName}'s inventory refused {item.itemName} — returned to the player");
                return false;
            }
            GameLog.Info(TAG, $"Player gave {item.itemName} to {_currentNPCName}");
            return true;
        }

        /// <summary>
        /// True when <paramref name="choice"/> has no faction acts, or every one of them would apply now
        /// (<see cref="Game.Factions.PlayerFactionState.CanApply"/>). No <c>WorldStateManager</c> = refused. DialogueUI
        /// disables the button otherwise.
        /// </summary>
        public bool CanApplyFactionActs(ChoiceOption choice)
        {
            if (choice == null || !choice.HasFactionActs) return true;
            // Quiet: DialogueUI asks for every choice on every redraw. No Core → refused.
            return WorldStateManager.Instance != null && WorldStateManager.Instance.Factions.CanApply(choice.factionActs);
        }

        /// <summary>
        /// Gold the choice costs now: its <c>goldCost</c> plus the current fine of each of its PayFine faction acts
        /// (spec-faction-5-witnessed-murder-and-fine). Teaching choices ignore faction acts.
        /// </summary>
        public int EffectiveGoldCost(ChoiceOption choice)
        {
            if (choice == null) return 0;
            if (choice is TeachChoiceOption || !choice.HasFactionActs) return choice.goldCost;
            return choice.goldCost + Game.Factions.MurderRules.FineCost(choice.factionActs, CurrentFactionState());
        }

        /// <summary>True when the player has at least <paramref name="amount"/> gold (a ChoiceOption.goldCost).</summary>
        public bool CanAffordGold(int amount) => amount <= 0 || (_goldSystem != null && _goldSystem.Gold >= amount);

        /// <summary>True when the player holds <paramref name="count"/> of <paramref name="item"/> (a ChoiceOption.requiredItem).</summary>
        public bool HasChoiceItem(ItemSO item, int count = 1) =>
            item == null || ChoiceItemRules.Holds(BagCount(item), IsWorn(item), count);

        private int BagCount(ItemSO item) => _playerInventory != null ? _playerInventory.CountOf(item) : 0;
        private bool IsWorn(ItemSO item) => _playerEquipment != null && _playerEquipment.IsEquipped(item);

        // The requiredItem leaves the player: consumed, or into the NPC's inventory (giveToNpc). A worn copy is unequipped
        // first (back into the bag) and worn again if the hand-over fails, so a refused choice changes nothing.
        private bool HandOverChoiceItem(ChoiceOption choice)
        {
            ItemSO item = choice.requiredItem;
            bool unequipped = false;
            if (ChoiceItemRules.Locate(BagCount(item), IsWorn(item)) == ChoiceItemSource.Equipped)
            {
                foreach (var pair in _playerEquipment.Equipped)
                {
                    if (pair.Value != item) continue;
                    _playerEquipment.Unequip(pair.Key);
                    unequipped = true;
                    break;
                }
                if (BagCount(item) <= 0)
                {
                    GameLog.Warn(TAG, $"{item.itemName} couldn't be unequipped into the inventory — choice refused");
                    return false;
                }
            }
            // Several units: SelectChoice checked they are all in the bag; what moved before a refusal goes back.
            int moved = 0;
            while (moved < choice.RequiredCount && (choice.giveToNpc ? GiveItemToNpc(item) : TakeChoiceItem(item))) moved++;
            if (moved == choice.RequiredCount) return true;
            for (; moved > 0; moved--)
            {
                if (choice.giveToNpc && _currentNPCInventory != null) _currentNPCInventory.TryConsume(item);
                _playerInventory.ReturnItem(item);
            }
            if (unequipped) _playerEquipment.Equip(item);
            return false;
        }

        // The player hands the item over: one unit leaves the player's inventory (consumed, not given to the NPC).
        private bool TakeChoiceItem(ItemSO item)
        {
            if (_playerInventory == null)
            {
                GameLog.Error(TAG, $"Choice needs {item.itemName} but _playerInventory is not assigned — choice refused");
                return false;
            }
            if (!_playerInventory.TryConsume(item))
            {
                GameLog.Warn(TAG, $"Choice needs {item.itemName} — it couldn't be taken from the player");
                return false;
            }
            GameLog.Info(TAG, $"Player handed {item.itemName} to {_currentNPCName}");
            return true;
        }

        // The player pays the NPC: deducted from the player's GoldSystem, coins added to the NPC's inventory (lootable back).
        private bool PayChoiceGold(int amount)
        {
            if (_goldSystem == null)
            {
                GameLog.Error(TAG, $"Choice costs {amount} gold but GoldSystem is not assigned — choice refused");
                return false;
            }
            if (!_goldSystem.TrySpend(amount))
            {
                GameLog.Warn(TAG, $"Choice costs {amount} gold — the player can't pay it");
                return false;
            }
            if (_currentNPCInventory != null && _goldItem != null)
                _currentNPCInventory.AddItems(_goldItem, amount);
            else
                GameLog.Warn(TAG, $"Paid {amount} gold but the NPC has no InventorySystem or _goldItem is unassigned — coins not stored");
            GameLog.Info(TAG, $"Player paid {amount} gold to {_currentNPCName}");
            return true;
        }

        /// <summary>
        /// Returns available start nodes for the current NPC, re-evaluated to pick up
        /// played-state changes that occurred during this session.
        /// Called by DialogueUI when restoring the topic list after a chain completes.
        /// </summary>
        public StartDialogueNode[] GetCurrentStartNodes()
        {
            if (_currentGraph == null) return System.Array.Empty<StartDialogueNode>();
            StartDialogueNode[] nodes = _currentGraph.GetAvailableStartNodes(_currentNPCMemory);
            // While a faction of this NPC shuns the player, only the marked topics stay (read live: a choice may have
            // just changed the standing). Otherwise a fine topic shows only while a fine is owed (spec-faction-5).
            if (CurrentShunningFaction() == null)
                return ShunnedRules.TopicsWhenNotShunned(nodes, _currentNpcEntity, CurrentFactionState());
            return ShunnedRules.KeptTopics(nodes, _currentNpcEntity, CurrentFactionState());
        }

        // ── Shunned (spec-faction-4-shunned-behavior) ─────────────────────────

        private static Game.Factions.PlayerFactionState CurrentFactionState()
        {
            WorldStateManager wsm = WorldStateManager.Instance;
            return wsm != null ? wsm.Factions : null;
        }

        /// <summary>The current NPC's faction that shuns the player now, or null.</summary>
        private Game.Factions.FactionSO CurrentShunningFaction() =>
            ShunnedRules.ShunningFaction(_currentNpcEntity, CurrentFactionState());

        // Talk while shunned: a brush-off line. No kept topic → a forced line that closes the dialogue; otherwise the
        // line, then the kept topics (+ Farewell).
        private void OpenBrushOff(NPCDialogueRequestData data, Game.Factions.FactionSO shunning, StartDialogueNode[] keptTopics)
        {
            SpokenLine line = ShunnedRules.BrushOffLine(_currentNpcEntity, shunning, ref _brushOffLastIndex);
            EnterDialogue(data.speaker);
            if (keptTopics.Length == 0)
            {
                ClearContext();
                _currentRequester = data.requester; // its close request still closes the line
                _dialogueUI.OpenLine(data.npcName, line.Text);
                SpeakLine(line, data.npcEntity, data.speaker);
                GameLog.Info(TAG, $"{data.npcName} brushes the player off (shunned by {shunning.name})");
                return;
            }
            _dialogueUI.Open(data.npcName, keptTopics);
            ShowLineWithoutTopic(line);
            GameLog.Info(TAG, $"{data.npcName} brushes the player off (shunned by {shunning.name}) — {keptTopics.Length} topic(s) kept");
        }

        // A line outside any topic: its end shows the topic list and records nothing.
        private void ShowLineWithoutTopic(SpokenLine line)
        {
            _currentStartNode = null;
            _lineWithoutTopic = true;
            AdvanceToNode(GetOpeningLineNode(line, null));
        }

        /// <summary>
        /// Returns true if the player currently meets the gold, LP, and stat requirements for the choice.
        /// Called by DialogueUI to set button interactable state.
        /// Does NOT check whether a skill is already learned — use requiredMemory authoring for that.
        /// </summary>
        public bool CanAffordTeachChoice(TeachChoiceOption choice) =>
            choice != null && GetTeachCostShortfall(choice) == TeachCostShortfall.None;

        /// <summary>
        /// What the choice gives and costs right now (spec-tiered-stat-training-costs): a skill's own price, or the stat
        /// points priced by the choice's training curve (else ProgressionConfig's) at the current base stat. Used for the
        /// label, the affordability check and the payment, so the price shown is the price paid.
        /// </summary>
        public TeachQuote GetTeachQuote(TeachChoiceOption choice)
        {
            if (choice == null) return TeachQuote.Invalid;
            if (choice.IsSkill)
            {
                if (choice.skill != null) return TeachQuote.Skill(choice.skill.lpCost, choice.goldCost);
                GameLog.Error(TAG, $"GetTeachQuote: '{choice.text}' is SkillBased with no skill assigned — choice unavailable");
                return TeachQuote.Invalid;
            }

            if (choice.statToUpgrade == StatType.Defense)
            {
                GameLog.Error(TAG, $"GetTeachQuote: '{choice.text}' trains Defense, which has no base value — choice unavailable");
                return TeachQuote.Invalid;
            }
            if (_playerStats == null)
            {
                GameLog.Error(TAG, "GetTeachQuote: PlayerStats not assigned — stat training unavailable");
                return TeachQuote.Invalid;
            }

            StatTrainingCurveSO curve = choice.trainingCurveOverride;
            if (curve == null && _progressionConfig == null)
                GameLog.Error(TAG, "GetTeachQuote: ProgressionConfigSO not assigned on DialogueSystem — no default training curve");
            else if (curve == null)
                curve = _progressionConfig.statTrainingCurve;

            TeachQuote quote = StatTraining.Quote(
                curve, _playerStats.GetBaseStat(choice.statToUpgrade), choice.statPoints, choice.limitStat);
            if (!quote.IsValid)
                GameLog.Error(TAG, $"GetTeachQuote: no usable training curve for '{choice.text}' " +
                    $"({(curve != null ? curve.name + " has no bands" : "no default curve")}) — training unavailable");
            return quote;
        }

        /// <summary>Which of the choice's costs (gold / LP / stat and skill requirements) the player can't currently meet.</summary>
        public TeachCostShortfall GetTeachCostShortfall(TeachChoiceOption choice) =>
            GetTeachCostShortfall(choice, GetTeachQuote(choice));

        /// <summary>Same, for a quote already taken from <see cref="GetTeachQuote"/>. An invalid quote is never payable.</summary>
        public TeachCostShortfall GetTeachCostShortfall(TeachChoiceOption choice, TeachQuote quote)
        {
            var shortfall = TeachCostShortfall.None;
            if (choice == null) return shortfall;
            if (!quote.IsValid) return TeachCostShortfall.Gold | TeachCostShortfall.LearningPoints;

            if (quote.Gold > 0 && (_goldSystem == null || _goldSystem.Gold < quote.Gold))
                shortfall |= TeachCostShortfall.Gold;

            if (quote.Lp > 0 && (_lpSystem == null || _lpSystem.CurrentLP < quote.Lp))
                shortfall |= TeachCostShortfall.LearningPoints;

            // Requirements only apply to skill choices (stat path has no prerequisites).
            if (choice.IsSkill)
            {
                if (choice.skill.statsRequirements.Count > 0 &&
                    (_playerStats == null || !_playerStats.ValidateStats(choice.skill.statsRequirements)))
                    shortfall |= TeachCostShortfall.Stats;
                if (_playerSkills != null && !_playerSkills.HasRequiredSkills(choice.skill))
                    shortfall |= TeachCostShortfall.Skills;
            }

            return shortfall;
        }

        // ── Seen state (persisted, no events) ────────────────────────────────

        /// <summary>True once the player has picked this topic (in any session of this save).</summary>
        public bool IsTopicSeen(StartDialogueNode node) => node != null && IsSeen(node, node.Id);

        /// <summary>True once the player has picked this choice of <paramref name="node"/>.</summary>
        public bool IsChoiceSeen(ChoiceDialogueNode node, ChoiceOption choice) =>
            node != null && IsSeen(node, node.ChoiceSeenId(choice));

        private bool IsSeen(DialogueNode node, string id)
        {
            if (!HasId(node, id)) return false;
            return WorldStateManager.Instance != null && WorldStateManager.Instance.IsDialogueSeen(id);
        }

        private void MarkSeen(DialogueNode node, string id)
        {
            if (!HasId(node, id) || WorldStateManager.Instance == null) return;
            WorldStateManager.Instance.MarkDialogueSeen(id);
        }

        // Empty id = asset never validated in the editor (or choice not part of the node): not tracked, warned once.
        private bool HasId(DialogueNode node, string id)
        {
            if (!string.IsNullOrEmpty(id)) return true;
            if (_warnedNoId.Add(node))
                GameLog.Warn(TAG, $"Dialogue node '{node.name}' has no id — seen state not tracked (reimport / validate the asset)");
            return false;
        }

        /// <summary>
        /// Sells the choice at its <see cref="GetTeachQuote"/> price: LearnSkill() (skill) or UpgradeStat() (stat).
        /// Nothing is spent when any cost can't be met.
        /// Advances to choice.confirmNextNode on success (null = close dialogue), or denyNextNode when stat is at cap.
        /// </summary>
        public void ApplyTeachChoice(TeachChoiceOption choice)
        {
            if (choice == null) return;

            TeachQuote quote = GetTeachQuote(choice);
            if (!quote.IsValid) return; // GetTeachQuote logged why; nothing spent

            if (choice.IsSkill)
            {
                if (_playerSkills == null)
                {
                    GameLog.Warn(TAG, "ApplyTeachChoice: PlayerSkills not assigned — skill not granted");
                    AdvanceToNode(choice.confirmNextNode);
                    return;
                }

                // Guard: skill already learned (author omitted requiredMemory gate): nothing is spent.
                if (_playerSkills.HasSkill(choice.skill.skillId))
                {
                    GameLog.Warn(TAG, $"ApplyTeachChoice: skill '{choice.skill.displayName}' already learned — requiredMemory gate missing on this TeachChoiceOption");
                    AdvanceToNode(choice.confirmNextNode);
                    return;
                }
            }
            else if (quote.IsAtCap)
            {
                if (choice.denyNextNode == null)
                    GameLog.Warn(TAG, $"ApplyTeachChoice: {choice.statToUpgrade} at cap ({choice.limitStat}) but denyNextNode is null — closing dialogue");
                else
                    GameLog.Info(TAG, $"ApplyTeachChoice: {choice.statToUpgrade} at cap ({choice.limitStat}) — routing to denyNextNode");
                AdvanceToNode(choice.denyNextNode);
                return;
            }

            // All or nothing: every cost is checked before anything is spent.
            TeachCostShortfall shortfall = GetTeachCostShortfall(choice, quote);
            if (shortfall != TeachCostShortfall.None)
            {
                GameLog.Error(TAG, $"ApplyTeachChoice: '{choice.text}' refused, short on {shortfall} — nothing spent");
                return;
            }

            if (choice.IsSkill)
            {
                // LearnSkill() spends the LP itself; the gold is taken only once the skill is granted.
                if (!_playerSkills.LearnSkill(choice.skill))
                {
                    GameLog.Error(TAG, $"ApplyTeachChoice: LearnSkill({choice.skill.displayName}) failed unexpectedly — nothing spent");
                    return;
                }
                if (quote.Gold > 0) _goldSystem.TrySpend(quote.Gold);
            }
            else
            {
                _lpSystem.TrySpendLP(quote.Lp); // always > 0: training always costs LP
                if (quote.Gold > 0) _goldSystem.TrySpend(quote.Gold);
                _playerStats.UpgradeStat(choice.statToUpgrade, quote.Points);
            }

            AdvanceToNode(choice.confirmNextNode);
        }

        // One runtime text node reused for every opening line (never an asset: no id, no seen state).
        private TextDialogueNode GetOpeningLineNode(SpokenLine line, DialogueNode next)
        {
            if (_openingLineNode == null)
            {
                _openingLineNode = ScriptableObject.CreateInstance<TextDialogueNode>();
                _openingLineNode.name = "RuntimeOpeningLine";
                _openingLineNode.hideFlags = HideFlags.DontSave;
            }
            _openingLine = line;
            _openingLineNode.text = line.Text;
            _openingLineNode.nextNode = next;
            return _openingLineNode;
        }

        private void OnDestroy()
        {
            if (_openingLineNode != null) Destroy(_openingLineNode);
        }

        private void ClearContext()
        {
            _currentNPCMemory = null;
            _currentGraph = null;
            _currentNPCInventory = null;
            _currentNPCGoldSystem = null;
            _currentStartNode = null;
            _currentNPCName = null;
            _currentRequester = null;
            _currentNpcEntity = null;
            _currentSpeaker = null;
            _lineWithoutTopic = false;
        }

        private TeachChoiceOption[] FilterLearnedSkillChoices(TeachChoiceOption[] choices)
        {
            if (_playerSkills == null || choices.Length == 0) return choices;
            var result = new System.Collections.Generic.List<TeachChoiceOption>(choices.Length);
            foreach (var choice in choices)
            {
                if (choice == null) continue;
                if (choice.teachingType == TeachingType.SkillBased && choice.skill != null && _playerSkills.HasSkill(choice.skill.skillId))
                    continue;
                result.Add(choice);
            }
            return result.Count == choices.Length ? choices : result.ToArray();
        }

        public void Close()
        {
            if (_giveItemUI != null && _giveItemUI.IsOpen) _giveItemUI.Close();
            if (_dialogueUI == null) return;
            _dialogueUI.Close();
            IsOpen = false;
            EndStage();
            if (_playerStateManager != null)
                _playerStateManager.SetInDialogue(false);
            ClearContext();
            if (_onSpeechCut != null) _onSpeechCut.Raise(new SpeechCut(SpeechCutKind.DialogueClosed));
            CursorManager.Lock();
            GameLog.Info(TAG, "Closed dialogue");
        }
    }
}
