using Game.Core;
using Game.Dialogue;
using UnityEngine;

namespace Game.Animations
{
    /// <summary>
    /// Plays the gesture of the line its NPC is saying (spec-dialogue-talking-gestures), through
    /// <see cref="HumanoidAnimationBridge"/>. Ticked by <see cref="HumanoidAIAnimationDriver"/>. Polls
    /// <see cref="DialogueStage"/> and the Animator and waits for no event, so whatever ends the line releases the gesture; a
    /// gesture whose NPC stops updating still ends by itself (the state leaves at the end of its clip).
    /// </summary>
    public class DialogueGesturePlayer
    {
        private const string TAG = "[DialogueGesture]";
        private const float PROBE_START = 0.1f; // the probe starts this far ahead of the body's axis
        private static readonly RaycastHit[] s_hits = new RaycastHit[16];

        private readonly HumanoidAnimationBridge _bridge;
        private readonly Transform _body;
        private uint _servedSerial;
        private uint _waitingSerial;
        private float _turnWaited;
        private DialogueMood _mood;
        private int _lastGesture = -1;
        private DialogueGestureSetSO _lastSet;
        private bool _warnedMissingState;

        public DialogueGesturePlayer(HumanoidAnimationBridge bridge, Transform body)
        {
            _bridge = bridge;
            _body = body;
        }

        /// <summary>Seconds of a full weight fade while the gesture blends in or out; 0 until a first gesture played.</summary>
        public float BlendTime { get; private set; }

        /// <param name="speaking">This NPC is the one talking to the player.</param>
        /// <param name="toPlayer">Flat way from it to the player; zero = unknown.</param>
        public void Tick(bool speaking, Vector3 toPlayer, bool inCombat, float deltaTime)
        {
            bool playing = _bridge.IsUpperBodyGesture;
            bool hasLine = speaking && DialogueStage.HasLine;
            if (!speaking) _lastGesture = -1; // never twice in a row within a talk; the next talk is free
            if (!playing && !hasLine) return; // almost every NPC, almost always

            DialogueGestureSetSO set = DialogueStage.Config != null ? DialogueStage.Config.gestures : null;
            uint serial = DialogueStage.LineSerial;
            if (hasLine && serial != _waitingSerial)
            {
                _waitingSerial = serial;
                _turnWaited = 0f;
            }
            DialogueMood mood = set != null ? set.Effective(DialogueStage.LineMood) : DialogueStage.LineMood;

            GestureStep step = DialogueGestureRules.Next(
                hasLine: hasLine && set != null,
                interrupted: inCombat || _bridge.IsBaseFullBody || _bridge.IsUpperBodyAction,
                newLine: serial != _servedSerial,
                playing: playing,
                sameMood: mood == _mood,
                nearlyOver: set != null && playing && _bridge.GestureTimeLeft < set.minTimeLeft,
                hasGesture: set != null && set.Has(mood),
                settled: !_bridge.IsBaseInTransition,
                facing: set == null || toPlayer == Vector3.zero || Vector3.Angle(_body.forward, toPlayer) <= set.facingAngle,
                turnWaited: _turnWaited,
                maxTurnWait: set != null ? set.maxTurnWait : 0f);

            switch (step)
            {
                case GestureStep.WaitForTurn:
                    _turnWaited += deltaTime;
                    break;
                case GestureStep.Keep:
                    _servedSerial = serial;
                    break;
                case GestureStep.Start:
                    _servedSerial = serial;
                    Play(set, mood, toPlayer);
                    break;
                case GestureStep.Release:
                    // In a fight the state leaves for the carry pose by itself (IsInCombat), under the draw clip.
                    if (!inCombat) _bridge.StopGesture(set != null ? set.crossfadeTime : 0f);
                    break;
            }
        }

        /// <summary>
        /// The NPC was hit: its gesture stops and this line gets no other. An NPC that doesn't fight back keeps talking, and
        /// the hit reaction has no full-body state that would end the gesture by itself.
        /// </summary>
        public void Interrupt(bool inCombat)
        {
            _servedSerial = DialogueStage.LineSerial;
            if (!inCombat && _bridge.IsUpperBodyGesture) _bridge.StopGesture(BlendTime); // in a fight: like Release
        }

        private void Play(DialogueGestureSetSO set, DialogueMood mood, Vector3 toPlayer)
        {
            if (set != _lastSet)
            {
                _lastSet = set;
                _lastGesture = -1;
            }
            // Toward the player: the body may still be turning there.
            Vector3 forward = toPlayer == Vector3.zero ? _body.forward : toPlayer.normalized;
            float lowRoom = RoomInFront(set, forward, set.counterHeight - set.probeBand);
            float highRoom = RoomInFront(set, forward, set.counterHeight);
            int index = set.Pick(mood, lowRoom, highRoom, _lastGesture, Random.value);
            bool played = index >= 0 && _bridge.PlayGesture(set.gestures[index].StateHash, set.crossfadeTime);
            if (!played)
            {
                if (index >= 0 && !_warnedMissingState)
                {
                    _warnedMissingState = true;
                    GameLog.Warn(TAG, $"{_body.name}: no Animator state for '{set.gestures[index].clip.name}' — run Tools/Characters/Build Dialogue Gestures");
                }
                _lastGesture = -1; // this line shows the idle: the next one may take any gesture
                if (_bridge.IsUpperBodyGesture) _bridge.StopGesture(set.crossfadeTime); // another mood, nothing that fits
                return;
            }
            _lastGesture = index;
            _mood = mood;
            BlendTime = set.blendTime;
        }

        // Metres free from the NPC's axis toward the player, in the band of heights that starts at bottom: a counter, a wall
        // or somebody its hands would go through. Its own colliders are skipped (the ragdoll bones are solid, on Default).
        private float RoomInFront(DialogueGestureSetSO set, Vector3 forward, float bottom)
        {
            float room = set.LongestReach();
            float radius = set.probeRadius;
            Vector3 start = _body.position + forward * PROBE_START;
            int count = Physics.CapsuleCastNonAlloc(start + Vector3.up * (bottom + radius),
                start + Vector3.up * (bottom + Mathf.Max(radius, set.probeBand - radius)), radius, forward, s_hits, room,
                set.obstacleMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = s_hits[i];
                if (hit.collider.transform.IsChildOf(_body)) continue;
                // Distance 0 = already touching at the start.
                room = Mathf.Min(room, hit.distance <= 0f ? 0f : PROBE_START + hit.distance + radius);
            }
            return room;
        }
    }
}
