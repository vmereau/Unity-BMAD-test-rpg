using Game.Core;
using Game.Dialogue;
using Game.World;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    public class DialogueUI : MonoBehaviour, IPointerClickHandler
    {
        private const string TAG = "[DialogueUI]";

        private const string LABEL_CONTINUE = "Continue";
        private const string LABEL_END = "End";
        private const string LABEL_TRADE = "Trade";
        private const int MAX_SLOTS = DialogueOptionFormat.MAX_KEYED_SLOTS;

        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _npcNameText;
        [SerializeField] private TMP_Text _responseText;
        [SerializeField] private TMP_Text _choiceNodeText;
        [SerializeField] private GameObject _topicsScrollView;
        [SerializeField] private Transform _topicsContainer;
        [SerializeField] private GameObject _topicButtonPrefab;
        [SerializeField] private DialogueSystem _dialogueSystem;
        [SerializeField] private GameObject _responseWrapper;
        [SerializeField] private Button _nextNodeButton;

        [Header("Readability")]
        [Tooltip("Label of _nextNodeButton: Continue / End / Trade.")]
        [SerializeField] private TMP_Text _nextNodeLabel;
        [Tooltip("Typewriter speed for NPC lines (unscaled time). 0 = instant.")]
        [SerializeField, Min(0f)] private float _charsPerSecond = 60f;
        [Tooltip("Seconds after new content appears during which keys / clicks are ignored (Escape excepted).")]
        [SerializeField, Min(0f)] private float _inputGrace = 0.2f;

        [Header("Slate band (set by Tools/UI/Build Slate Dialogue)")]
        [Tooltip("\"[ESC] LEAVE\" hint: shown only while Escape closes the dialogue (topic list, forced line / topic).")]
        [SerializeField] private GameObject _escapeHint;
        [Tooltip("Top padding of TopicsContent (the gap under the hairline above the rows); the list cap allows for it.")]
        [SerializeField, Min(0f)] private float _optionsInset = 10f;
        [Tooltip("Tallest the option list gets (rows only, about 6 rows); longer lists scroll.")]
        [SerializeField, Min(40f)] private float _maxOptionsHeight = 250f;
        [Tooltip("Width the line and the choice prompt wrap at (band width minus padding), used to cap their height.")]
        [SerializeField, Min(100f)] private float _textWidth = 976f;
        [Tooltip("Lines of a text-node line shown before it is cut with an ellipsis.")]
        [SerializeField, Min(1)] private int _maxLineLines = 10;
        [Tooltip("Lines of a choice prompt shown before it is cut with an ellipsis.")]
        [SerializeField, Min(1)] private int _maxPromptLines = 4;

        private InputSystem_Actions _input;
        private InputAction[] _slotActions; // [0..9] = keys 1-9, [9] = key 0

        // _slotCallbacks[1..9] = keys 1-9, [10] = key 0. Index 0 unused. In Text state [1] is the advance action.
        private readonly System.Action[] _slotCallbacks = new System.Action[MAX_SLOTS + 1];

        private enum DisplayState { Topics, Text, Choices }
        private DisplayState _state = DisplayState.Topics;
        private DialogueNode _pendingNextNode;
        private StartDialogueNode[] _cachedStartNodes = System.Array.Empty<StartDialogueNode>();
        private bool _forcedLine; // NPC-initiated single line: any advance / Escape closes the dialogue
        private bool _forcedTopic; // NPC-initiated topic: no topic list; Escape closes at any point, the chain's end closes

        private float _shownAt;
        private bool _revealing;
        private TMP_Text _revealText; // ResponseText (Text state) or Choice Text (Choices state prompt)
        private CanvasGroup _optionsGroup; // on _topicsScrollView: hides the option rows while a choice prompt reveals
        private ScrollRect _optionsScroll;
        private LayoutElement _optionsLayout; // on _topicsScrollView: its height follows the rows, capped
        private float _revealStart;
        private int _revealTotal;

        private void Awake()
        {
            _input = new InputSystem_Actions();
            _slotActions = new[]
            {
                _input.UI.DialogueOption1, _input.UI.DialogueOption2, _input.UI.DialogueOption3,
                _input.UI.DialogueOption4, _input.UI.DialogueOption5, _input.UI.DialogueOption6,
                _input.UI.DialogueOption7, _input.UI.DialogueOption8, _input.UI.DialogueOption9,
                _input.UI.DialogueOption0,
            };

            if (_nextNodeButton != null)
            {
                _nextNodeButton.onClick.AddListener(TryAdvance);
                // Not selectable by navigation: once clicked it would stay selected and the UI module's Submit (Enter)
                // would fire it again in the same frame as DialogueAdvance.
                var nav = _nextNodeButton.navigation;
                nav.mode = Navigation.Mode.None;
                _nextNodeButton.navigation = nav;
            }
            if (_topicsScrollView != null)
            {
                if (!_topicsScrollView.TryGetComponent(out _optionsGroup))
                    _optionsGroup = _topicsScrollView.AddComponent<CanvasGroup>();
                _topicsScrollView.TryGetComponent(out _optionsScroll);
                _topicsScrollView.TryGetComponent(out _optionsLayout);
            }
            if (_panel != null)
                _panel.SetActive(false);
        }

        private void OnEnable()
        {
            if (_input == null) return;
            _input.UI.Enable();
            _input.UI.Cancel.performed += HandleCancel;
            _input.UI.DialogueAdvance.performed += HandleAdvance;
            foreach (var action in _slotActions)
                action.performed += HandleSlot;
        }

        private void OnDisable()
        {
            if (_input == null) return;
            _input.UI.Cancel.performed -= HandleCancel;
            _input.UI.DialogueAdvance.performed -= HandleAdvance;
            foreach (var action in _slotActions)
                action.performed -= HandleSlot;
            _input.UI.Disable();
        }

        private void OnDestroy()
        {
            _input?.Dispose();
        }

        private void Update()
        {
            if (!_revealing || _revealText == null) return;
            int visible = DialogueReveal.VisibleCount(Time.unscaledTime - _revealStart, _charsPerSecond, _revealTotal);
            _revealText.maxVisibleCharacters = visible;
            if (visible >= _revealTotal)
            {
                CompleteReveal();
                MarkShown(); // the rows just appeared: the input grace starts now, not when the reveal began
            }
        }

        // ── Input handlers ──────────────────────────────────────────────────────

        private void HandleSlot(InputAction.CallbackContext ctx)
        {
            int index = System.Array.IndexOf(_slotActions, ctx.action);
            if (index < 0) return;
            int slot = index + 1;

            if (_state == DisplayState.Text)
            {
                if (slot == 1) TryAdvance();
                return;
            }
            if (!IsInputAllowed()) return;
            // Choices state: the rows are hidden while the prompt reveals; a key only completes it (never picks).
            if (_revealing)
            {
                SkipReveal();
                return;
            }
            _slotCallbacks[slot]?.Invoke();
        }

        private void HandleAdvance(InputAction.CallbackContext _)
        {
            if (_state == DisplayState.Text)
                TryAdvance();
            else if (_revealing && IsInputAllowed())
                SkipReveal();
        }

        private void HandleCancel(InputAction.CallbackContext ctx)
        {
            if (_state != DisplayState.Topics && !_forcedLine && !_forcedTopic) return;
            // This Escape belongs to the Give window (it may have closed it earlier in this frame).
            if (_dialogueSystem != null && _dialogueSystem.IsGiveWindowOpenOrJustClosed) return;
            if (_dialogueSystem != null)
                _dialogueSystem.Close();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_state == DisplayState.Text)
                TryAdvance();
            else if (_revealing && IsInputAllowed())
                SkipReveal();
        }

        /// <summary>
        /// Single advance entry point (click, key 1, DialogueAdvance, next button): finishes a running reveal,
        /// otherwise runs the Text-state advance action. Ignored during the input grace.
        /// </summary>
        private void TryAdvance()
        {
            if (_state != DisplayState.Text) return;
            if (!IsInputAllowed()) return;
            if (_revealing)
            {
                SkipReveal();
                return;
            }
            _slotCallbacks[1]?.Invoke();
        }

        private void SkipReveal()
        {
            CompleteReveal();
            MarkShown(); // a second press in the same burst (Enter + Submit, double-click) must not skip the line / pick
        }

        // ── Public API ──────────────────────────────────────────────────────────

        /// <summary>Opens the dialogue panel showing a list of StartDialogueNode topics.</summary>
        public void Open(string npcName, StartDialogueNode[] startNodes)
        {
            if (_panel == null)
            {
                GameLog.Error(TAG, "Panel not assigned — cannot open dialogue UI");
                return;
            }

            _forcedLine = false;
            _forcedTopic = false;
            _cachedStartNodes = startNodes;

            _panel.SetActive(true);

            if (_npcNameText != null)
                _npcNameText.text = npcName;

            RestoreTopics();
            GameLog.Info(TAG, $"DialogueUI opened with {startNodes.Length} topic(s)");
        }

        /// <summary>
        /// Opens the panel on a single NPC-initiated line (no topic list). Click, slot 1, the advance keys, the next
        /// button or Escape close the dialogue.
        /// </summary>
        public void OpenLine(string npcName, string line)
        {
            if (_panel == null)
            {
                GameLog.Error(TAG, "Panel not assigned — cannot open dialogue UI");
                return;
            }

            _forcedLine = true;
            _forcedTopic = false;
            _cachedStartNodes = System.Array.Empty<StartDialogueNode>();
            _panel.SetActive(true);

            if (_npcNameText != null)
                _npcNameText.text = npcName;

            ClearContents();
            _pendingNextNode = null;

            _slotCallbacks[1] = () =>
            {
                if (_dialogueSystem != null)
                    _dialogueSystem.Close();
            };

            ShowNpcLine(line, LABEL_END);
            GameLog.Info(TAG, "DialogueUI opened on a forced line");
        }

        /// <summary>
        /// Opens the panel for an NPC-initiated topic (no topic list): the caller then starts the topic. Escape closes the
        /// dialogue at any point, and the end of the chain closes it instead of showing the topic list — unless
        /// <paramref name="thenTopics"/>: then the chain ends on the NPC's normal topic list, like a picked topic.
        /// </summary>
        public void OpenForcedTopic(string npcName, bool thenTopics = false)
        {
            if (_panel == null)
            {
                GameLog.Error(TAG, "Panel not assigned — cannot open dialogue UI");
                return;
            }

            _forcedLine = false;
            _forcedTopic = !thenTopics; // RestoreTopics re-queries the topics at the chain's end
            _cachedStartNodes = System.Array.Empty<StartDialogueNode>();
            _panel.SetActive(true);

            if (_npcNameText != null)
                _npcNameText.text = npcName;

            ClearContents();
            _pendingNextNode = null;
            GameLog.Info(TAG, thenTopics ? "DialogueUI opened on a forced topic (then topics)" : "DialogueUI opened on a forced topic");
        }

        /// <summary>Displays a TextDialogueNode: shows text and waits for key/click to advance.</summary>
        public void ShowTextNode(DialogueNode node)
        {
            ClearContents();
            _pendingNextNode = node.nextNode;

            _slotCallbacks[1] = () =>
            {
                if (_pendingNextNode != null)
                    _dialogueSystem.AdvanceToNode(_pendingNextNode);
                else
                {
                    _dialogueSystem.NotifyTopicCompleted();
                    RestoreTopics();
                }
            };

            ShowNpcLine(node.text, _pendingNextNode != null ? LABEL_CONTINUE : LABEL_END);
        }

        /// <summary>Displays a ShopDialogueNode: shows text and opens the trade UI on advance.</summary>
        public void ShowShopNode(ShopDialogueNode node, System.Action onShopOpened)
        {
            ClearContents();
            _pendingNextNode = null;
            _slotCallbacks[1] = () => onShopOpened?.Invoke();
            ShowNpcLine(node.text, LABEL_TRADE);
        }

        /// <summary>Displays a ChoiceDialogueNode: shows NPC text and the provided (pre-filtered) choices.</summary>
        public void ShowChoiceNode(ChoiceDialogueNode node, ChoiceOption[] availableChoices)
        {
            ClearContents();
            ShowChoicePrompt(node.text);

            int slot = 1;
            foreach (var choice in availableChoices)
            {
                if (choice == null) continue;
                AddChoiceButton(node, choice, slot++);
            }
            // Every option filtered out (memory gates): without a way out the player would be stuck (Escape only
            // works on the topic list).
            if (slot == 1)
            {
                GameLog.Warn(TAG, $"Choice node '{node.name}' has no available choice — adding Leave");
                AddLeaveButton(null, slot);
            }

            SetState(DisplayState.Choices);
        }

        /// <summary>Displays a TeachChoiceDialogueNode: NPC text above teaching choices with cost labels, followed by a Leave button.</summary>
        public void ShowTeachChoiceNode(TeachChoiceDialogueNode node, TeachChoiceOption[] availableChoices)
        {
            ClearContents();
            ShowChoicePrompt(node.text);

            int slot = 1;
            foreach (var choice in availableChoices)
            {
                if (choice == null) continue;
                AddTeachChoiceButton(choice, slot++);
            }
            AddLeaveButton(node.nextNode, slot);

            SetState(DisplayState.Choices);
        }

        public void Close()
        {
            if (_panel != null)
                _panel.SetActive(false);

            ClearContents();

            _pendingNextNode = null;
            _cachedStartNodes = System.Array.Empty<StartDialogueNode>();
            _forcedLine = false;
            _forcedTopic = false;
            SetState(DisplayState.Topics);

            GameLog.Info(TAG, "DialogueUI closed");
        }

        // ── Private Helpers ─────────────────────────────────────────────────────

        // The Give window sits over the dialogue: keys / clicks must not reach the choices behind it.
        private bool IsInputAllowed() => DialogueReveal.IsInputAllowed(Time.unscaledTime - _shownAt, _inputGrace)
                                         && !(_dialogueSystem != null && _dialogueSystem.IsGiveWindowOpen);

        private void MarkShown() => _shownAt = Time.unscaledTime;

        private void SetState(DisplayState state)
        {
            _state = state;
            bool showResponse = state == DisplayState.Text;
            bool showTopics   = state is DisplayState.Topics or DisplayState.Choices;
            if (_responseWrapper)
                _responseWrapper.SetActive(showResponse);
            if (_topicsScrollView)
                _topicsScrollView.SetActive(showTopics);
            // Every new list starts at the top (TopicsContent pivot is top: y = 0 is the first row).
            if (showTopics && _optionsScroll != null && _optionsScroll.content != null)
            {
                _optionsScroll.StopMovement();
                // Fresh bounds now, so the auto-hide scrollbar doesn't flash for a frame after a longer list. The scroll
                // view first: it widens the viewport back when the bar hides, so rows are measured at their real width.
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_optionsScroll.transform);
                LayoutRebuilder.ForceRebuildLayoutImmediate(_optionsScroll.content);
                _optionsScroll.content.anchoredPosition = new Vector2(_optionsScroll.content.anchoredPosition.x, 0f);
                // The band hugs its content: the list is as tall as its rows, up to about six of them, then scrolls.
                if (_optionsLayout != null)
                    _optionsLayout.preferredHeight =
                        Mathf.Min(LayoutUtility.GetPreferredHeight(_optionsScroll.content), _optionsInset + _maxOptionsHeight);
            }
            if (_escapeHint != null)
                _escapeHint.SetActive(state == DisplayState.Topics || _forcedLine || _forcedTopic);
            MarkShown();
        }

        /// <summary>Text state: shows only this node's <paramref name="line"/> and starts revealing it.</summary>
        private void ShowNpcLine(string line, string advanceLabel)
        {
            if (_nextNodeLabel != null)
                _nextNodeLabel.text = advanceLabel;

            SetState(DisplayState.Text);
            StartReveal(_responseText, line, _maxLineLines);
        }

        /// <summary>
        /// Choices state: NPC prompt above the options, revealed like a text-node line. The option rows stay hidden
        /// until the reveal completes.
        /// </summary>
        private void ShowChoicePrompt(string text)
        {
            if (_choiceNodeText == null) return;
            bool hasText = !string.IsNullOrEmpty(text);
            _choiceNodeText.gameObject.SetActive(hasText);
            if (hasText)
                StartReveal(_choiceNodeText, text, _maxPromptLines);
            else
                _choiceNodeText.text = string.Empty;
        }

        private void StartReveal(TMP_Text target, string line, int maxLines)
        {
            if (target == null) return;
            _revealText = target;
            target.text = line ?? string.Empty;
            CapHeight(target, maxLines);
            // Lay the band out at the new height before counting: the text cuts with an ellipsis, so a mesh built in
            // the previous line's (shorter) rect would count only the characters that fitted there.
            if (_panel != null) LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_panel.transform);
            target.maxVisibleCharacters = 0;
            target.ForceMeshUpdate(true);
            _revealTotal = target.textInfo.characterCount;
            _revealStart = Time.unscaledTime;
            _revealing = _revealTotal > 0 && _charsPerSecond > 0f;
            if (_revealing)
                SetOptionsVisible(false);
            else
                CompleteReveal();
        }

        /// <summary>
        /// The band grows with its text: the line's layout height is its wrapped height, capped at
        /// <paramref name="maxLines"/> lines (the rest is cut by the text's ellipsis), so the band never climbs too high.
        /// </summary>
        private void CapHeight(TMP_Text target, int maxLines)
        {
            if (!target.TryGetComponent(out LayoutElement layout)) return;
            float capped = target.GetPreferredValues(LinesSample(maxLines), _textWidth, 0f).y;
            float full = target.GetPreferredValues(target.text, _textWidth, 0f).y;
            layout.preferredHeight = Mathf.Min(full, capped);
        }

        /// <summary>"A\nA\n…" with <paramref name="lines"/> lines: its height includes the line spacing between them.</summary>
        private static string LinesSample(int lines) =>
            lines <= 1 ? "A" : new System.Text.StringBuilder().Insert(0, "A\n", lines - 1).Append('A').ToString();

        private void CompleteReveal()
        {
            _revealing = false;
            if (_revealText != null)
                _revealText.maxVisibleCharacters = int.MaxValue;
            SetOptionsVisible(true);
        }

        private void SetOptionsVisible(bool visible)
        {
            if (_optionsGroup == null) return;
            _optionsGroup.alpha = visible ? 1f : 0f;
            _optionsGroup.interactable = visible;
            _optionsGroup.blocksRaycasts = visible;
        }

        /// <summary>Back to the NPC's topic list after a chain ends (also called by DialogueSystem after a Give-window choice).</summary>
        public void RestoreTopics()
        {
            // A forced topic has no topic list to go back to: its end closes the dialogue.
            if (_forcedTopic)
            {
                if (_dialogueSystem != null)
                    _dialogueSystem.Close();
                return;
            }

            ClearContents();
            _pendingNextNode = null;

            // Re-query to pick up played-state changes that occurred within this session
            if (_dialogueSystem != null)
                _cachedStartNodes = _dialogueSystem.GetCurrentStartNodes();

            // Unseen topics first, then the ones already picked (dimmed); numbered in display order.
            int nextSlot = 1;
            if (_cachedStartNodes != null)
            {
                foreach (var node in DialogueOptionFormat.OrderUnseenFirst(_cachedStartNodes, IsTopicDimmed))
                {
                    if (node == null) continue;
                    AddStartNodeButton(node, nextSlot++);
                }
            }
            AddFarewellButton(nextSlot);
            SetState(DisplayState.Topics);
        }

        /// <summary>
        /// Instantiates an option row: key cap (none past slot 10), Trade / Teach tag, label, and ASKED when
        /// <paramref name="seen"/>; wires the click and, when a key exists, the slot. Null <paramref name="action"/> =
        /// unavailable row (greyed, no hover, does nothing). <paramref name="richSuffix"/> is appended unescaped.
        /// </summary>
        private void AddOptionButton(string text, int slot, System.Action action,
            DialogueOptionTag tag = DialogueOptionTag.None, bool seen = false, string richSuffix = null)
        {
            if (_topicsContainer == null || _topicButtonPrefab == null) return;

            var btnGO = Instantiate(_topicButtonPrefab, _topicsContainer);
            var row = btnGO.GetComponent<DialogueOptionRowUI>();
            if (row != null)
                row.Bind(DialogueOptionFormat.KeyLabel(slot), DialogueOptionFormat.Label(text, richSuffix), tag,
                    DialogueOptionFormat.State(seen, action != null));
            else
                GameLog.Warn(TAG, "Topic button prefab has no DialogueOptionRowUI — run Tools/UI/Build Slate Dialogue");

            var btn = btnGO.GetComponent<Button>();
            if (btn != null)
            {
                btn.interactable = action != null;
                if (action != null)
                    btn.onClick.AddListener(() =>
                    {
                        if (IsInputAllowed()) action();
                    });
            }

            if (slot <= MAX_SLOTS)
                _slotCallbacks[slot] = action;
        }

        private void AddStartNodeButton(StartDialogueNode node, int slot)
        {
            var captured = node;
            DialogueOptionTag tag = DialogueOptionFormat.Classify(node);
            string text = _dialogueSystem != null ? _dialogueSystem.TopicLabel(node) : node.text;
            AddOptionButton(text, slot, () =>
            {
                if (captured.nextNode == null)
                {
                    GameLog.Warn(TAG, $"StartDialogueNode '{captured.text}' has no nextNode — ignoring click");
                    return;
                }
                _dialogueSystem.StartTopic(captured);
            }, tag, IsTopicDimmed(node));
        }

        // Trade / Teach topics are services the player comes back for: never marked asked or sorted down.
        private bool IsTopicDimmed(StartDialogueNode node) =>
            node != null && _dialogueSystem != null
            && DialogueOptionFormat.Classify(node) == DialogueOptionTag.None
            && _dialogueSystem.IsTopicSeen(node);

        // Always added (even past slot 10, then without a number key) so the player can never be trapped.
        private void AddFarewellButton(int slot)
        {
            AddOptionButton("Farewell", slot, () =>
            {
                if (_dialogueSystem != null)
                    _dialogueSystem.Close();
            });
        }

        private void AddChoiceButton(ChoiceDialogueNode node, ChoiceOption choice, int slot)
        {
            var captured = choice;
            DialogueOptionTag tag = DialogueOptionFormat.Classify(choice.nextNode);
            bool seen = tag == DialogueOptionTag.None && _dialogueSystem != null && _dialogueSystem.IsChoiceSeen(node, choice);
            // A paid choice the player can't afford is an unavailable row (greyed, no action), its cost in the danger colour.
            // The cost includes the fine of a PayFine faction act (spec-faction-5).
            int goldCost = _dialogueSystem != null ? _dialogueSystem.EffectiveGoldCost(choice) : choice.goldCost;
            bool canAfford = goldCost <= 0 || (_dialogueSystem != null && _dialogueSystem.CanAffordGold(goldCost));
            // A choice that hands over an item (or an item of a category) is disabled the same way while the player
            // doesn't hold one.
            bool hasItem = _dialogueSystem != null && _dialogueSystem.HasChoiceGoods(choice);
            // A choice whose faction acts would be refused (e.g. an exclusive membership) is disabled too, with no line.
            bool actsOk = _dialogueSystem != null && _dialogueSystem.CanApplyFactionActs(choice);
            bool canPick = canAfford && hasItem && actsOk; // false = unavailable row (no action)
            System.Action action = null;
            if (canPick)
                action = () =>
                {
                    if (!_dialogueSystem.SelectChoice(captured, node)) return;
                    if (captured.nextNode == null)
                        RestoreTopics();
                };
            AddOptionButton(choice.text, slot, action, tag, seen,
                DialogueOptionFormat.ChoiceCostLabel(goldCost, canAfford,
                    DialogueOptionFormat.ChoiceGoodsName(choice), hasItem));
        }

        private void AddTeachChoiceButton(TeachChoiceOption choice, int slot)
        {
            TeachCostShortfall shortfall = _dialogueSystem != null
                ? _dialogueSystem.GetTeachCostShortfall(choice)
                : TeachCostShortfall.Gold | TeachCostShortfall.LearningPoints | TeachCostShortfall.Stats;
            bool canAfford = shortfall == TeachCostShortfall.None;

            // Unaffordable choices are shown disabled and have no slot callback (pressing their key does nothing).
            System.Action action = null;
            if (canAfford)
            {
                var captured = choice;
                action = () =>
                {
                    if (_dialogueSystem == null) return;
                    _dialogueSystem.ApplyTeachChoice(captured);
                };
            }
            // Teach choices are repeatable purchases: never marked as asked. An unaffordable one is unavailable (no
            // action: greyed) with the unpayable cost parts in the danger colour.
            AddOptionButton(choice.text, slot, action,
                richSuffix: DialogueOptionFormat.CostLabel(choice, shortfall));
        }

        // Teach nodes (always, even past slot 10) and choice nodes left with no option. Plays exitNode — the teach
        // node's own nextNode, e.g. "Come back when you're ready" — when set, otherwise ends the topic.
        private void AddLeaveButton(DialogueNode exitNode, int slot)
        {
            AddOptionButton("Leave", slot, () =>
            {
                if (_dialogueSystem == null) return;
                if (exitNode != null)
                {
                    _dialogueSystem.AdvanceToNode(exitNode);
                    return;
                }
                _dialogueSystem.NotifyTopicCompleted();
                RestoreTopics();
            });
        }

        /// <summary>
        /// Clears buttons, slot callbacks and texts. Hides <c>_choiceNodeText</c> — every Choices-state method must
        /// re-show it (<see cref="ShowChoicePrompt"/>).
        /// </summary>
        private void ClearContents()
        {
            ClearTopicButtons();
            CompleteReveal();
            if (_responseText != null)
                _responseText.text = string.Empty;
            if (_choiceNodeText != null)
            {
                _choiceNodeText.text = string.Empty;
                _choiceNodeText.gameObject.SetActive(false);
            }
        }

        private void ClearTopicButtons()
        {
            System.Array.Clear(_slotCallbacks, 0, _slotCallbacks.Length);
            if (_topicsContainer == null) return;
            for (int i = _topicsContainer.childCount - 1; i >= 0; i--)
            {
                // Destroy is deferred: deactivate first so this frame's layout / scroll bounds ignore the old rows.
                var child = _topicsContainer.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

    }
}
