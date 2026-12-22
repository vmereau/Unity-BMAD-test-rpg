using Game.Core;
using Game.Dialogue;
using Game.World;
using UnityEngine;

namespace Game.AI
{
    /// <summary>
    /// A dialogue choice that ends in a fight (spec-dialogue-brawl): the choice carries <c>_signal</c>, and once the dialogue
    /// has closed this NPC brawls the player (<see cref="EntityBrain.StartBrawl"/>). It only starts the fight: the outcome is
    /// the ordinary one (a knockout, unless the choice also made him hostile; looting, save in combat), and whatever the
    /// choice means for a quest is its own facts. Heard only from this NPC's own conversation, so NPCs may share a signal.
    /// Give the choice <c>closesDialogue</c> and no <c>nextNode</c>: with one, the player is back on the topic list after it
    /// and the fight waits until he leaves the conversation.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EntityBrain))]
    public class DialogueBrawl : MonoBehaviour
    {
        private const string TAG = "[DialogueBrawl]";

        internal enum Step { Wait, Start, Drop }

        [Tooltip("The choice's signal (ChoiceOption.signal) that starts the fight.")]
        [SerializeField] private DialogueSignalSO _signal;
        [Tooltip("On: he puts his weapon away for this fight. Off: he fights with what he carries.")]
        [SerializeField] private bool _useFists = true;
        [Tooltip("On: one against one, nobody joins either side and no crowd gathers. Off: an ordinary camp brawl.")]
        [SerializeField] private bool _solo = true;
        [Tooltip("Listened to: OnDialogueSignal.")]
        [SerializeField] private GameEventSO_DialogueSignal _onDialogueSignal;

        private EntityBrain _brain;
        private bool _pending;

        private void Awake()
        {
            _brain = GetComponent<EntityBrain>();
            if (_signal == null || _onDialogueSignal == null)
                GameLog.Error(TAG, $"{name}: needs a signal and _onDialogueSignal — the choice never starts the fight");
        }

        // An NPC that can never brawl is a setup error: say it at load, not after the pick (whose facts are already set).
        private void Start()
        {
            bool hasRange = TryGetComponent(out PersistentID id) && id.Entity != null && id.Entity.DetectionRange > 0f;
            if (!hasRange || !TryGetComponent(out EntityMeleeAttacker _))
                GameLog.Error(TAG, $"{name}: can't brawl (needs an EntityMeleeAttacker and an entity with DetectionRange > 0) — the choice never starts the fight");
        }

        private void OnEnable()
        {
            if (_onDialogueSignal != null) _onDialogueSignal.AddListener(HandleDialogueSignal);
        }

        private void OnDisable()
        {
            if (_onDialogueSignal != null) _onDialogueSignal.RemoveListener(HandleDialogueSignal);
            _pending = false;
        }

        private void HandleDialogueSignal(DialogueSignalData data)
        {
            // The conversation is still staged on the pick.
            if (!Accepts(_signal, data.signal, DialogueStage.Speaker, _brain.SpeechSource)) return;
            _pending = true;
            GameLog.Info(TAG, $"{name}: '{_signal.name}' — fight once the dialogue closes");
        }

        private void Update()
        {
            if (!_pending) return;
            Step step = NextStep(CursorManager.IsLocked, _brain.IsInCombat);
            if (step == Step.Wait) return;
            _pending = false;
            if (step == Step.Drop)
            {
                GameLog.Warn(TAG, $"{name}: already in combat when the dialogue closed — no brawl of its own");
                return;
            }
            if (!_brain.StartBrawl(TargetRegistry.Player, _useFists, _solo))
                GameLog.Warn(TAG, $"{name}: can't brawl the player now (no melee attacker, down, dead, or the player is down) — no fight");
        }

        /// <summary>This NPC's signal, picked in his own conversation. By speaker, not by name: camp NPCs can share a name.</summary>
        internal static bool Accepts(DialogueSignalSO own, DialogueSignalSO picked, Transform speaker, Transform ownSource) =>
            own != null && picked == own && speaker != null && speaker == ownSource;

        /// <summary>
        /// Waits for the dialogue (cursor free) to close. Combat that broke out meanwhile (or a warning at someone), with
        /// the player or anyone else, is left as it is: a brawl on top would turn it into a solo fist fight, or away from an attacker.
        /// </summary>
        internal static Step NextStep(bool dialogueClosed, bool inCombat)
        {
            if (!dialogueClosed) return Step.Wait;
            return inCombat ? Step.Drop : Step.Start;
        }
    }
}
