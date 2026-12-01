using System.Collections.Generic;
using System.Text;
using Game.AI;
using Game.Audio;
using Game.Core;
using Game.Economy;
using Game.Inventory;
using Game.Progression;
using Game.World;
using UnityEngine;

namespace Game.Player
{
    /// <summary>
    /// Player-side pickpocket resolver (spec-pickpocket-core), on the Player root. Publishes the tier and config to
    /// <see cref="PickpocketGate"/> for the NPC prompt, answers <c>OnPickpocketRequested</c> and runs the real-time
    /// push-your-luck attempt: holding Interact reaches one pocket layer per step, releasing takes what was reached,
    /// holding to the notice (or being seen) gets the player caught. Rules: <see cref="PickpocketRules"/>. The HUD polls
    /// the read-only attempt state below (continuous value, like <c>AimSpreadUI</c>).
    /// </summary>
    public class PlayerPickpocket : MonoBehaviour
    {
        private const string TAG = "[Pickpocket]";

        [SerializeField] private PickpocketConfigSO _config;
        [SerializeField] private PlayerSkills _skills;
        [SerializeField] private PlayerStats _stats;
        [SerializeField] private InventorySystem _inventory;
        [Tooltip("Player purse: receives the mark's purse.")]
        [SerializeField] private GoldSystem _gold;

        [Header("Events")]
        [SerializeField] private GameEventSO_PickpocketRequest _onPickpocketRequested;
        [Tooltip("Each taken stack is raised as a Pickpocket theft (bystanders react, StolenGoodsTracker records it).")]
        [SerializeField] private GameEventSO_TheftCommitted _onTheftCommitted;
        [Tooltip("OnSkillLearned: refreshes the tier.")]
        [SerializeField] private GameEventSO_String _onSkillLearned;
        [Tooltip("OnLoadFinished: refreshes the tier (restored skills raise nothing).")]
        [SerializeField] private GameEventSO_Void _onLoadFinished;
        [Tooltip("OnLoadStarted: a running attempt is dropped (the mark is about to be restored).")]
        [SerializeField] private GameEventSO_Void _onLoadStarted;
        [SerializeField] private GameEventSO_TitledToast _onTitledToast;

        [Header("Sounds (2D)")]
        [SerializeField] private GameEventSO_SfxRequest _onSfxRequested;
        [SerializeField] private SoundCueSO _twitchCue;
        [SerializeField] private SoundCueSO _takeCue;
        [SerializeField] private SoundCueSO _caughtCue;

        private InputSystem_Actions _input;
        private FactionMember _self;
        private PlayerStateManager _stateManager;
        private readonly PocketLayer[] _steps = new PocketLayer[3];
        private readonly List<(ItemSO item, int count)> _collect = new List<(ItemSO item, int count)>();
        private readonly List<(ItemSO item, int count)> _taken = new List<(ItemSO item, int count)>();

        // Current attempt.
        private Transform _mark;
        private EntityBrain _markBrain;
        private InventorySystem _markInventory;
        private GoldSystem _markPurse;
        private int _takenPurse;
        private PickpocketPockets _markPockets;
        private PersistentID _markId;
        private PickpocketMarkState _startState;
        private PickpocketTier _tier;

        public bool IsAttempting { get; private set; }
        public string MarkName { get; private set; } = string.Empty;
        public int StepCount { get; private set; }
        public float HoldTime { get; private set; }
        public float StepTime { get; private set; }
        public float NoticeTime { get; private set; }
        public float TwitchTime { get; private set; }
        public int StepsReached { get; private set; }
        public bool Twitched { get; private set; }

        /// <summary>The layer reached by step <paramref name="index"/> (0-based) of the current attempt.</summary>
        public PocketLayer GetStep(int index) => _steps[Mathf.Clamp(index, 0, _steps.Length - 1)];

        private void Awake()
        {
            _self = GetComponent<FactionMember>();
            _stateManager = GetComponent<PlayerStateManager>();
            _input = new InputSystem_Actions();
            if (!IsWired)
                GameLog.Warn(TAG, "PlayerPickpocket: config, skills, inventory, gold or the request channel is unassigned — pickpocketing is off");
            else if (_config.goldItem == null)
                GameLog.Warn(TAG, "PickpocketConfig.goldItem is unassigned — a taken purse can't be asked back by witnesses");
        }

        private void OnEnable()
        {
            if (_input == null) return;
            _input.Player.Enable();
            _onPickpocketRequested?.AddListener(HandleRequest);
            _onSkillLearned?.AddListener(HandleSkillLearned);
            _onLoadFinished?.AddListener(HandleLoadFinished);
            _onLoadStarted?.AddListener(HandleLoadStarted);
            PublishTier();
        }

        private void OnDisable()
        {
            if (_input == null) return;
            _onPickpocketRequested?.RemoveListener(HandleRequest);
            _onSkillLearned?.RemoveListener(HandleSkillLearned);
            _onLoadFinished?.RemoveListener(HandleLoadFinished);
            _onLoadStarted?.RemoveListener(HandleLoadStarted);
            EndAttempt();
            _input.Player.Disable();
            PickpocketGate.Clear(this);
        }

        private void OnDestroy() => _input?.Dispose();

        // Skills restore in Awake / load; Start covers a learned set that was already there before OnEnable ran.
        private void Start() => PublishTier();

        private void HandleSkillLearned(string _) => PublishTier();
        private void HandleLoadFinished(bool _) => PublishTier();
        private void HandleLoadStarted(bool _) => EndAttempt();

        private bool IsWired => _config != null && _skills != null && _inventory != null && _gold != null &&
                                _onPickpocketRequested != null;

        private void PublishTier()
        {
            PickpocketTier tier = PickpocketTier.None;
            if (IsWired)
            {
                if (_skills.HasSkill(_config.expertSkillId)) tier = PickpocketTier.Expert;
                else if (_skills.HasSkill(_config.beginnerSkillId)) tier = PickpocketTier.Beginner;
            }
            PickpocketGate.Publish(tier, _config, this);
        }

        private void HandleRequest(PickpocketRequest request)
        {
            if (IsAttempting || request.mark == null || _config == null) return;
            var presence = request.mark.GetComponent<NPCPresence>();
            if (presence == null || !presence.CanPickpocket) return; // the gate moved since the press

            _mark = request.mark;
            _markBrain = _mark.GetComponent<EntityBrain>();
            _markInventory = _mark.GetComponent<InventorySystem>();
            _markPockets = _mark.GetComponent<PickpocketPockets>();
            _markPurse = _mark.GetComponent<GoldSystem>();
            _markId = _mark.GetComponent<PersistentID>();
            _tier = PickpocketGate.PlayerTier;
            if (_markBrain == null) { ClearMark(); return; }

            StepCount = PickpocketPockets.BuildSteps(_markInventory, _markPurse, _markPockets, _tier, _steps);
            if (StepCount == 0) { ClearMark(); return; }
            PickpocketMarkState state = _markBrain.GetPickpocketMarkState(_config.walkingSpeed);
            _startState = state;
            int dexterity = _stats != null ? _stats.Dexterity : 0;
            float difficulty = PickpocketRules.Difficulty(PickpocketRules.StateDifficulty(state, _config), dexterity,
                _config.dexterityPerPoint, _tier, _config.expertBonus);
            MarkName = presence.NameTag;

            if (PickpocketRules.IsAutoSuccess(difficulty))
            {
                GameLog.Info(TAG, $"Auto-success on {MarkName} ({state}, difficulty 0)");
                try { Take(StepCount); }
                finally { ClearMark(); }
                return;
            }

            NoticeTime = PickpocketRules.NoticeTime(difficulty, _config.maxNoticeTime, _config.minNoticeTime);
            TwitchTime = PickpocketRules.TwitchTime(NoticeTime, _tier, _config.tellLead, _config.expertTellLead);
            StepTime = PickpocketRules.StepTime(_tier, _config.layerTime, _config.expertReachSpeed);
            HoldTime = 0f;
            StepsReached = 0;
            Twitched = false;
            IsAttempting = true;
            PickpocketGate.SetAttemptActive(true);
            GameLog.Info(TAG, $"Attempt on {MarkName} ({state}, difficulty {difficulty:0.00}, notice {NoticeTime:0.00}s, " +
                              $"{StepCount} step(s) of {StepTime:0.00}s)");
        }

        private void Update()
        {
            if (!IsAttempting) return;
            // A menu or a character tab unlocked the cursor (tabs don't pause the world): drop the attempt, nothing happens.
            bool playerDown = !CursorManager.IsLocked || (_stateManager != null && (_stateManager.IsDead ||
                _stateManager.IsIncapacitated || _stateManager.IsScriptedHold || _stateManager.IsExecuting));
            if (playerDown || _mark == null || !_mark.gameObject.activeInHierarchy || _markBrain == null)
            {
                GameLog.Info(TAG, "Attempt dropped: the player is busy or the mark is gone");
                EndAttempt();
                return;
            }
            PickpocketMarkState state = _markBrain.GetPickpocketMarkState(_config.walkingSpeed);
            // A sleeper that wakes under the player's hand has felt it: caught, whatever woke it.
            bool woke = _startState == PickpocketMarkState.Asleep && state != PickpocketMarkState.Asleep;
            if (!woke && state == PickpocketMarkState.None)
            {
                GameLog.Info(TAG, $"Attempt dropped: {MarkName} is busy");
                EndAttempt();
                return;
            }

            HoldTime = PickpocketRules.AdvanceHold(HoldTime, Time.deltaTime, Twitched, TwitchTime);
            Vector3 offset = _mark.position - transform.position;
            offset.y = 0f;
            bool sneaking = _self != null && _self.StealthTarget != null && _self.StealthTarget.IsSneaking;
            bool released = !_input.Player.Interact.IsPressed() || !sneaking || offset.magnitude > _config.reach;
            StepsReached = PickpocketRules.StepsReached(HoldTime, StepTime, _steps, StepCount);
            if (!Twitched && HoldTime >= TwitchTime)
            {
                Twitched = true;
                PlayCue(_twitchCue);
            }

            bool seen = woke || _markBrain.SeesTheftBy(_self);
            PickpocketOutcome outcome = PickpocketRules.Resolve(HoldTime, released, NoticeTime, StepsReached, seen);
            if (outcome == PickpocketOutcome.Ongoing) return;

            // End first: an exception while resolving must never leave the attempt running (re-resolved every frame).
            IsAttempting = false;
            PickpocketGate.SetAttemptActive(false);
            try
            {
                if (outcome == PickpocketOutcome.Take) Take(StepsReached);
                else if (outcome == PickpocketOutcome.Caught) Caught(seen);
                else GameLog.Info(TAG, $"Released before reaching anything — {MarkName} noticed nothing");
            }
            finally { ClearMark(); }
        }

        private void Take(int steps)
        {
            _taken.Clear();
            _takenPurse = 0;
            for (int s = 0; s < steps; s++)
            {
                if (_steps[s] == PocketLayer.Coins) TakePurse();
                _collect.Clear();
                PickpocketPockets.CollectLayer(_markInventory, _markPockets, _steps[s], _collect);
                for (int i = 0; i < _collect.Count; i++) TakeStack(_collect[i].item, _collect[i].count);
            }
            if (_taken.Count == 0 && _takenPurse == 0)
            {
                GameLog.Warn(TAG, $"Nothing could be taken from {MarkName}");
                return;
            }
            PlayCue(_takeCue);
            RaiseToast($"Pickpocketed · {MarkName}", FormatTaken(_taken, _takenPurse));
        }

        // The whole purse moves to the player's; the theft records it as gold units (the config's gold item) so a catching
        // bystander's give-back asks for it.
        private void TakePurse()
        {
            if (_markPurse == null || _gold == null) return;
            int amount = _markPurse.TakeAll();
            if (amount <= 0) return;
            _gold.Add(amount);
            _takenPurse += amount;
            GoldItemSO goldItem = _config.goldItem;
            int units = goldItem != null && goldItem.GoldValue > 0 ? Mathf.Max(1, amount / goldItem.GoldValue) : 0;
            RaiseTheft(goldItem, units, $"{amount} gold");
        }

        // Moves one stack mark → player. Units the player can't hold go back to the mark; only moved units are stolen.
        private void TakeStack(ItemSO item, int count)
        {
            int removed = 0;
            while (removed < count && _markInventory.TryConsume(item)) removed++;
            if (removed == 0) return;
            int added = _inventory.AddItems(item, removed);
            if (added < removed) _markInventory.AddItems(item, removed - added);
            if (added == 0) return;
            _taken.Add((item, added));
            RaiseTheft(item, added, $"{added} × {item.itemName}");
            MarkTaken(item);
        }

        // A key / quest item the mark needs: its takenFact feeds quest notes (spec-pickpocket-consequence-notes). No toast.
        private void MarkTaken(ItemSO item)
        {
            WorldFact fact = _markPockets != null ? _markPockets.TakenFactOf(item) : null;
            if (fact == null) return;
            WorldStateManager wsm = WorldStateManager.Instance;
            if (wsm == null)
            {
                GameLog.Warn(TAG, $"No WorldStateManager — '{fact.name}' not set for {item.itemName}");
                return;
            }
            if (wsm.GetFact(fact)) return;
            wsm.SetWorldEvent(fact, true);
            GameLog.Info(TAG, $"{item.itemName} taken from {MarkName} — set {fact.name}");
        }

        private void RaiseTheft(ItemSO item, int count, string what)
        {
            int id = TheftIds.Next();
            GameLog.Info(TAG, $"Theft #{id}: pickpocketed {what} from {MarkName}");
            PersistentID markEntity = _markId;
            _onTheftCommitted?.Raise(new TheftCommittedData
            {
                theftId = id,
                thief = transform,
                position = _mark.position,
                owner = markEntity != null ? markEntity.Entity as Game.NPC.NPCEntity : null,
                kind = TheftKind.Pickpocket,
                objectName = MarkName,
                ownerObject = _mark,
                item = count > 0 ? item : null,
                itemCount = count,
            });
        }

        private void Caught(bool seen)
        {
            GameLog.Info(TAG, seen ? $"{MarkName} saw the hand in its pocket — caught" : $"Held too long — {MarkName} noticed");
            PlayCue(_caughtCue);
            _markBrain.HandlePickpocketCaught(_self, _config);
            RaiseToast($"Caught · {MarkName}", "Nothing taken");
        }

        private void EndAttempt()
        {
            if (IsAttempting) PickpocketGate.SetAttemptActive(false);
            IsAttempting = false;
            ClearMark();
        }

        private void ClearMark()
        {
            _mark = null;
            _markBrain = null;
            _markInventory = null;
            _markPockets = null;
            _markPurse = null;
            _markId = null;
        }

        private void PlayCue(SoundCueSO cue)
        {
            if (cue != null && _onSfxRequested != null) _onSfxRequested.Play(cue, Vector3.zero);
        }

        private void RaiseToast(string title, string body) =>
            _onTitledToast?.Raise(new TitledToast { title = title.ToUpperInvariant(), body = body });

        /// <summary>"12 coins, Rusty key, Bread ×2" — the purse plus coin items, summed by value.</summary>
        public static string FormatTaken(IReadOnlyList<(ItemSO item, int count)> taken, int purse)
        {
            var sb = new StringBuilder();
            int coins = Mathf.Max(0, purse);
            for (int i = 0; i < taken.Count; i++)
                if (taken[i].item is GoldItemSO gold) coins += gold.GoldValue * taken[i].count;
            if (coins > 0) sb.Append(coins == 1 ? "1 coin" : $"{coins} coins");
            for (int i = 0; i < taken.Count; i++)
            {
                if (taken[i].item == null || taken[i].item is GoldItemSO) continue;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(taken[i].item.itemName);
                if (taken[i].count > 1) sb.Append(" ×").Append(taken[i].count);
            }
            return sb.ToString();
        }
    }
}
