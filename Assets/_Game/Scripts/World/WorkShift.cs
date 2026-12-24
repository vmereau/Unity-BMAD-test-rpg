using System;
using System.Collections.Generic;
using Game.AI;
using Game.Core;
using Game.Dialogue;
using UnityEngine;
using UnityEngine.AI;

namespace Game.World
{
    /// <summary>
    /// Hours of work the player lends somebody (the big saw at the timber yard): the choice carries <c>_signal</c>, and once the dialogue has
    /// closed the screen goes black with the sound of the work, the clock skips <c>_hours</c>, <c>_doneFact</c> is set, the player stands in front
    /// of the NPC and the first of <c>_topics</c> whose fact is true opens. The fade, the skip and the refusal with an enemy near are
    /// <see cref="SleepSystem"/>'s. Give the choice <c>closesDialogue</c> and no <c>nextNode</c>. Keep each topic in the NPC's memories too: the
    /// talk can be cut short.
    /// </summary>
    public class WorkShift : MonoBehaviour
    {
        private const string TAG = "[WorkShift]";
        private const float TALK_DISTANCE = 1.5f;
        private const float NAVMESH_REACH = 0.5f;
        private static readonly float[] Sides = { 0f, 40f, -40f, 80f, -80f, 130f, -130f, 180f };

        [Serializable]
        private struct ClosingTopic
        {
            [Tooltip("Empty = always.")]
            public Fact onlyIf;
            public StartDialogueNode topic;
        }

        [Tooltip("The choice's signal (ChoiceOption.signal) that starts the work.")]
        [SerializeField] private DialogueSignalSO _signal;
        [Tooltip("Listened to: OnDialogueSignal.")]
        [SerializeField] private GameEventSO_DialogueSignal _onDialogueSignal;
        [SerializeField, Min(0.5f)] private float _hours = 4f;
        [Tooltip("Set at the black of the fade, after the clock has moved.")]
        [SerializeField] private WorldFact _doneFact;
        [Tooltip("Who the player works with, and who talks to him afterwards.")]
        [SerializeField] private NPCPresence _npc;
        [Tooltip("The first one allowed opens when the picture is back.")]
        [SerializeField] private List<ClosingTopic> _topics = new List<ClosingTopic>();
        [Tooltip("Seconds of black, with the sound.")]
        [SerializeField, Min(0.5f)] private float _blackSeconds = 3f;
        [Tooltip("2D, on this object. Optional.")]
        [SerializeField] private AudioSource _sound;

        private bool _pending;

        private void Awake()
        {
            if (_signal == null || _onDialogueSignal == null || _doneFact == null || _npc == null)
                GameLog.Error(TAG, $"{name}: needs a signal, _onDialogueSignal, a fact and an NPC — the work never starts");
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
            if (_signal != null && data.signal == _signal) _pending = true;
        }

        private void Update()
        {
            if (!_pending || !CursorManager.IsLocked) return; // the dialogue is still open
            _pending = false;
            FactionMember player = TargetRegistry.Player;
            if (player == null || _npc == null || _doneFact == null) return;
            SleepSystem time = player.GetComponentInChildren<SleepSystem>();
            if (time == null)
            {
                GameLog.Warn(TAG, "No SleepSystem on the player — the work can't start");
                return;
            }
            if (time.PassTime(_hours, _blackSeconds, HandleBlack, () => PlaceInFront(player.transform), HandleDone) && _sound != null) _sound.Play();
        }

        private void HandleBlack()
        {
            if (WorldStateManager.Instance != null) WorldStateManager.Instance.SetFact(_doneFact, true);
            GameLog.Info(TAG, $"{name}: {_hours:0.#} hours of work done");
        }

        // The NPC's own routine has moved him during the black (the clock skipped), so the player goes to him.
        private void PlaceInFront(Transform player)
        {
            if (_npc == null || player == null) return;
            Vector3 at = _npc.transform.position;
            if (!NavMesh.SamplePosition(at, out NavMeshHit origin, 1.5f, NavMesh.AllAreas)) return;
            foreach (float side in Sides)
            {
                Vector3 spot = at + Quaternion.Euler(0f, side, 0f) * _npc.transform.forward * TALK_DISTANCE;
                if (!NavMesh.SamplePosition(spot, out NavMeshHit hit, NAVMESH_REACH, NavMesh.AllAreas)) continue;
                if (NavMesh.Raycast(origin.position, hit.position, out _, NavMesh.AllAreas)) continue; // something stands between them
                Vector3 look = at - hit.position;
                look.y = 0f;
                // CharacterController overrides transform writes while enabled — disable around the move.
                bool hasController = player.TryGetComponent(out CharacterController controller) && controller.enabled;
                if (hasController) controller.enabled = false;
                player.SetPositionAndRotation(hit.position, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : player.rotation);
                if (hasController) controller.enabled = true;
                return;
            }
            GameLog.Warn(TAG, $"{name}: no free place in front of {_npc.name} — the player stays where he is");
        }

        private void HandleDone()
        {
            WorldStateManager world = WorldStateManager.Instance;
            foreach (ClosingTopic closing in _topics)
            {
                if (closing.topic == null || (closing.onlyIf != null && (world == null || !world.GetFact(closing.onlyIf)))) continue;
                if (_npc != null && !_npc.RequestForcedTopic(closing.topic)) GameLog.Info(TAG, $"{_npc.name} can't talk now — his topic stays on his list");
                return;
            }
        }
    }
}
