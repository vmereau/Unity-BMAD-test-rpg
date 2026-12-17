using System.Collections.Generic;
using Game.Audio;
using Game.Core;
using UnityEngine;

namespace Game.AI
{
    /// <summary>
    /// Moves the face of an NPC whose head has blend shapes (spec-npc-talking-head-prototype): lips in step with the voice
    /// clip being heard, blinks, eyes on the player in a dialogue, a smile or a sad face for Warm and Sad lines. Added at
    /// spawn by <see cref="NpcHeadAppearance"/> when the head has a <see cref="FaceAnimationConfigSO"/>; other NPCs have none.
    /// Everything is <b>polled</b> (<see cref="SpeechPlayback"/>, <see cref="DialogueStage"/>, health), so a line cut in any
    /// way closes the mouth. Off screen or far, only the lids follow (a body seen from afar has its eyes shut). Rules: <see cref="FaceRules"/>.
    /// </summary>
    public class NpcFace : MonoBehaviour
    {
        private const string TAG = "[NpcFace]";
        private const int MOUTHS = 9; // MouthShape values; 0 = Rest has no shape
        private const float FULL = 100f; // blend shape weight of a shape fully on
        private const float WRITE_STEP = 0.0005f;
        private const float EYE_LEVEL = 0.63f; // of the head mesh's height, hidden neck included (1.72 m on 1.48 to 1.86 m): every fit keeps the eyes there

        private FaceAnimationConfigSO _config;
        private SkinnedMeshRenderer _renderer;
        private Transform _head;
        private Vector3 _headForward, _headUp, _eyes; // in the Head bone's space
        private EntityBrain _brain;
        private EntityHealth _health;

        private readonly Channel[] _mouth = new Channel[MOUTHS];
        private Channel _blink, _lookLeft, _lookRight, _lookUp, _lookDown, _smile, _sad;
        private Vector2 _gaze;
        private float _smileNow, _sadNow, _shut;
        private float _blinkTime, _nextBlink;
        private HashSet<AudioClip> _warnedClips;

        /// <summary>One blend shape: remembers its weight, so an unchanged one isn't written again.</summary>
        private struct Channel
        {
            public int Index; // -1 = the head doesn't have it
            public float Weight;

            public void Set(SkinnedMeshRenderer renderer, float weight)
            {
                if (Index < 0 || Mathf.Abs(weight - Weight) < WRITE_STEP && (weight > 0f || Weight == 0f)) return;
                Weight = weight;
                renderer.SetBlendShapeWeight(Index, weight * FULL);
            }
        }

        /// <summary>Called by <see cref="NpcHeadAppearance"/> once the head is on. False when the head can't move.</summary>
        public bool Setup(FaceAnimationConfigSO config, SkinnedMeshRenderer headRenderer)
        {
            _config = config;
            _renderer = headRenderer;
            enabled = config != null && headRenderer != null && headRenderer.sharedMesh != null
                      && headRenderer.sharedMesh.blendShapeCount > 0 && FindHeadBone();
            if (!enabled)
            {
                GameLog.Warn(TAG, $"{name}: no face config, no blend shapes or no Head bone — the face stays still");
                return false;
            }
            for (int i = 1; i < MOUTHS; i++) _mouth[i] = Find("Mouth_" + (MouthShape)i);
            _mouth[0].Index = -1;
            _blink = Find("Blink");
            _lookLeft = Find("LookLeft");
            _lookRight = Find("LookRight");
            _lookUp = Find("LookUp");
            _lookDown = Find("LookDown");
            _smile = Find("Smile");
            _sad = Find("Sad");
            TryGetComponent(out _brain);
            TryGetComponent(out _health);
            _gaze = Vector2.zero;
            _smileNow = _sadNow = _shut = 0f;
            ScheduleBlink();
            return true;
        }

        private Channel Find(string shape)
        {
            int index = _renderer.sharedMesh.GetBlendShapeIndex(shape);
            if (index < 0) GameLog.Warn(TAG, $"{name}: {_renderer.sharedMesh.name} has no shape {shape}");
            else _renderer.SetBlendShapeWeight(index, 0f); // the channel starts at 0: so must the renderer
            return new Channel { Index = index };
        }

        // The head meshes are baked facing +Z with Y up, so a bind pose gives the face's axes in its bone's space.
        private bool FindHeadBone()
        {
            Transform[] bones = _renderer.bones;
            Matrix4x4[] poses = _renderer.sharedMesh.bindposes;
            for (int i = 0; i < bones.Length && i < poses.Length; i++)
            {
                if (bones[i] == null || !bones[i].name.EndsWith(":Head")) continue;
                _head = bones[i];
                _headForward = poses[i].MultiplyVector(Vector3.forward).normalized;
                _headUp = poses[i].MultiplyVector(Vector3.up).normalized;
                Bounds bounds = _renderer.sharedMesh.bounds;
                _eyes = poses[i].MultiplyPoint3x4(new Vector3(0f, Mathf.Lerp(bounds.min.y, bounds.max.y, EYE_LEVEL), bounds.center.z));
                return true;
            }
            return false;
        }

        private void LateUpdate()
        {
            FactionMember player = TargetRegistry.Player;
            bool near = player == null
                        || (player.transform.position - transform.position).sqrMagnitude <= _config.maxDistance * _config.maxDistance;
            Transform voice = _brain != null ? _brain.SpeechSource : transform;
            FacePlan plan = FaceRules.Plan(_renderer.isVisible, near, _health != null && _health.IsDead,
                _health != null && _health.IsUnconscious, _health != null && _health.IsGettingUp,
                _brain != null && _brain.IsAsleep, DialogueStage.IsStaged && DialogueStage.Speaker == voice);
            if (!plan.Moves)
            {
                Rest(plan.EyesShut);
                return;
            }
            float dt = Time.deltaTime; // 0 while paused: everything holds
            // The voice plays at full speed through a slow motion: so do the lips.
            bool speaking = MoveMouth(plan.MaySpeak ? voice : null, Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f);
            MoveMood(plan.InDialogue, speaking, dt);
            MoveEyes(plan.EyesShut, plan.InDialogue ? player : null, dt);
        }

        private bool MoveMouth(Transform voice, float dt)
        {
            var shape = MouthShape.Rest;
            bool speaking = false;
            if (voice != null && SpeechPlayback.TryGet(voice, out SpokenSound sound))
            {
                if (sound.Mouth == null || sound.Mouth.IsEmpty) WarnNoTrack(sound.Clip);
                shape = FaceRules.MouthAt(sound.Mouth, sound.Time, _config.mouthLead);
                speaking = sound.Time > 0f;
            }
            float seconds = speaking ? _config.mouthBlend : _config.mouthRelease;
            for (int i = 1; i < MOUTHS; i++)
            {
                // Same speed for every position, whatever its strength: the one leaving and the one coming cross evenly.
                float target = i == (int)shape ? _config.mouthStrength : 0f;
                _mouth[i].Set(_renderer, FaceRules.Approach(_mouth[i].Weight, target, seconds, dt));
            }
            return speaking;
        }

        private void MoveMood(bool inDialogue, bool speaking, float dt)
        {
            (float smile, float sad) = inDialogue && DialogueStage.HasLine
                ? FaceRules.Mood(DialogueStage.LineMood, _config.smile, _config.sad)
                : (0f, 0f);
            float kept = FaceRules.MoodShare(speaking, _config.moodWhileSpeaking);
            _smileNow = FaceRules.Approach(_smileNow, smile * kept, _config.moodBlend, dt);
            _sadNow = FaceRules.Approach(_sadNow, sad * kept, _config.moodBlend, dt);
            _smile.Set(_renderer, _smileNow);
            _sad.Set(_renderer, _sadNow);
        }

        private void MoveEyes(bool shut, FactionMember lookAt, float dt)
        {
            float blink = 0f;
            if (shut)
            {
                _shut = FaceRules.Approach(Mathf.Max(_shut, _blink.Weight), 1f, _config.eyesShut, dt); // goes on from a blink
                if (_blinkTime > 0f) ScheduleBlink();
            }
            else
            {
                _shut = FaceRules.Approach(_shut, 0f, _config.eyesShut, dt);
                _blinkTime += dt;
                blink = FaceRules.Blink(_blinkTime - _nextBlink, _config.blinkClose, _config.blinkHold, _config.blinkOpen);
                if (_blinkTime >= _nextBlink + FaceRules.BlinkLength(_config.blinkClose, _config.blinkHold, _config.blinkOpen)) ScheduleBlink();
            }
            _blink.Set(_renderer, Mathf.Max(_shut, blink));

            Vector2 wanted = Vector2.zero;
            if (lookAt != null && !shut)
            {
                Vector3 forward = _head.TransformDirection(_headForward), up = _head.TransformDirection(_headUp);
                Vector3 to = lookAt.transform.position + Vector3.up * _config.playerEyeHeight - _head.TransformPoint(_eyes);
                Vector3 local = Quaternion.Inverse(Quaternion.LookRotation(forward, up)) * to;
                wanted = FaceRules.Gaze(FaceRules.AnglesTo(local), _config.lookSideDegrees, _config.lookUpDegrees,
                    _config.lookDownDegrees, _config.giveUpAngle);
            }
            _gaze = Vector2.MoveTowards(_gaze, wanted, _config.gazeSpeed * dt);
            _lookRight.Set(_renderer, FaceRules.LookWeight(_gaze.x, _config.lookSideDegrees, _blink.Weight));
            _lookLeft.Set(_renderer, FaceRules.LookWeight(-_gaze.x, _config.lookSideDegrees, _blink.Weight));
            _lookUp.Set(_renderer, FaceRules.LookWeight(_gaze.y, _config.lookUpDegrees, _blink.Weight));
            _lookDown.Set(_renderer, FaceRules.LookWeight(-_gaze.y, _config.lookDownDegrees, _blink.Weight));
        }

        private void ScheduleBlink()
        {
            _blinkTime = 0f;
            _nextBlink = Random.Range(_config.blinkEveryMin, _config.blinkEveryMax);
        }

        // Unseen: straight to where the face should be, so nothing is caught half-way when it comes back into view.
        // Unchanged weights aren't written again, so a resting face costs next to nothing.
        private void Rest(bool eyesShut)
        {
            _shut = eyesShut ? 1f : 0f;
            for (int i = 1; i < MOUTHS; i++) _mouth[i].Set(_renderer, 0f);
            _smileNow = _sadNow = 0f;
            _gaze = Vector2.zero;
            _smile.Set(_renderer, 0f);
            _sad.Set(_renderer, 0f);
            _lookLeft.Set(_renderer, 0f);
            _lookRight.Set(_renderer, 0f);
            _lookUp.Set(_renderer, 0f);
            _lookDown.Set(_renderer, 0f);
            _blink.Set(_renderer, _shut);
        }

        private void WarnNoTrack(AudioClip clip)
        {
            _warnedClips ??= new HashSet<AudioClip>();
            if (_warnedClips.Add(clip))
                GameLog.Warn(TAG, $"{name}: {clip.name} has no mouth data — lips stay closed (Tools/Audio/Make Lip Sync Data)");
        }
    }
}
