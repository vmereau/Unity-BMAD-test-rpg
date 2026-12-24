using Game.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace Game.AI
{
    /// <summary>
    /// A sound that loops while this NPC lies asleep (a snore): 3D, at his body, faded in and out. Stops the moment he wakes, is hurt or dies,
    /// since it only follows <see cref="EntityBrain.IsAsleep"/>. Makes its own <see cref="AudioSource"/>.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EntityBrain))]
    public class SleepSound : MonoBehaviour
    {
        private const string TAG = "[SleepSound]";
        private const float FADE_SECONDS = 0.6f;

        [Tooltip("Loops without a gap: the pause between two breaths is part of the clip.")]
        [SerializeField] private AudioClip _clip;
        [Tooltip("MainMixer/SFX.")]
        [SerializeField] private AudioMixerGroup _group;
        [SerializeField, Range(0f, 1f)] private float _volume = 0.3f;
        [Tooltip("Full volume up to here (m).")]
        [SerializeField, Min(0.1f)] private float _minDistance = 1.5f;
        [Tooltip("Silent from here on (m).")]
        [SerializeField, Min(1f)] private float _maxDistance = 12f;

        private EntityBrain _brain;
        private AudioSource _source;

        private void Awake()
        {
            _brain = GetComponent<EntityBrain>();
            if (_clip == null)
            {
                GameLog.Warn(TAG, $"{name}: no clip — sleeps silently");
                enabled = false;
                return;
            }
            _source = gameObject.AddComponent<AudioSource>();
            _source.clip = _clip;
            _source.loop = true;
            _source.playOnAwake = false;
            _source.spatialBlend = 1f;
            _source.rolloffMode = AudioRolloffMode.Linear;
            _source.dopplerLevel = 0f;
            _source.minDistance = _minDistance;
            _source.maxDistance = _maxDistance;
            _source.outputAudioMixerGroup = _group;
            _source.volume = 0f;
        }

        private void OnDisable()
        {
            if (_source == null) return;
            _source.Stop();
            _source.volume = 0f;
        }

        private void Update()
        {
            float target = _brain.IsAsleep ? _volume : 0f;
            if (target > 0f && !_source.isPlaying) _source.Play();
            _source.volume = Mathf.MoveTowards(_source.volume, target, _volume * Time.deltaTime / FADE_SECONDS);
            if (target <= 0f && _source.volume <= 0f && _source.isPlaying) _source.Stop();
        }
    }
}
