using Game.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace Game.Audio
{
    /// <summary>
    /// A sound of the landscape that never stops: the wind of a region (2D, by how far the listener is from its box) or water along a path
    /// (3D, played from the path's nearest point). Softer under a roof. The one place where gameplay may own a looping
    /// <see cref="AudioSource"/> outdoors; one-shots still go through <c>OnSfxRequested</c>.
    /// </summary>
    [DisallowMultipleComponent]
    public class AmbientLoop : MonoBehaviour
    {
        private const string TAG = "[AmbientLoop]";
        private const float FADE_PER_SECOND = 0.5f, FOLLOW_RATE = 3f, SILENT = 0.001f;

        [Tooltip("Must loop without a gap.")]
        [SerializeField] private AudioClip _clip;
        [Tooltip("MainMixer/SFX.")]
        [SerializeField] private AudioMixerGroup _group;
        [SerializeField, Range(0f, 1f)] private float _volume = 0.3f;
        [Tooltip("Share of the volume heard under a roof or underground.")]
        [SerializeField, Range(0f, 1f)] private float _underRoof = 0.35f;

        [Header("A region (no path)")]
        [Tooltip("World box where it is heard at full volume. Zero size: everywhere.")]
        [SerializeField] private Bounds _region;
        [SerializeField, Min(0f)] private float _fade = 60f;

        [Header("Water (a path)")]
        [Tooltip("Points in this object's space: the sound comes from the nearest one.")]
        [SerializeField] private Vector3[] _path = System.Array.Empty<Vector3>();
        [SerializeField, Min(0.1f)] private float _minDistance = 6f;
        [SerializeField, Min(1f)] private float _maxDistance = 60f;

        private AudioSource _source;
        private Vector3[] _world;
        private bool _placed;

        public bool IsPath => _path != null && _path.Length > 0;
        public AudioClip Clip => _clip;

        private void Awake()
        {
            if (_clip == null)
            {
                GameLog.Warn(TAG, $"{name}: no clip, stays silent");
                enabled = false;
                return;
            }
            _world = new Vector3[_path != null ? _path.Length : 0];
            for (int i = 0; i < _world.Length; i++) _world[i] = transform.TransformPoint(_path[i]);

            var holder = new GameObject("Source");
            holder.transform.SetParent(transform, false);
            _source = holder.AddComponent<AudioSource>();
            _source.clip = _clip;
            _source.loop = true;
            _source.playOnAwake = false;
            _source.dopplerLevel = 0f;
            _source.volume = 0f;
            _source.priority = 32;
            _source.outputAudioMixerGroup = _group;
            _source.spatialBlend = IsPath ? 1f : 0f;
            _source.rolloffMode = AudioRolloffMode.Linear;
            _source.minDistance = _minDistance;
            _source.maxDistance = _maxDistance;
            _source.spread = 90f;
        }

        private void OnDisable()
        {
            if (_source == null) return;
            _source.Stop();
            _source.volume = 0f;
        }

        private void Update()
        {
            float wanted = 0f;
            if (AmbientListener.TryGet(out Vector3 ear, out bool covered))
            {
                if (IsPath)
                {
                    Vector3 at = AmbienceRules.Nearest(_world, ear);
                    // Eased, or the water jumps to the other side of a bend.
                    _source.transform.position = _placed
                        ? Vector3.Lerp(_source.transform.position, at, 1f - Mathf.Exp(-FOLLOW_RATE * Time.unscaledDeltaTime)) : at;
                    _placed = true;
                    wanted = (at - ear).sqrMagnitude < _maxDistance * _maxDistance ? _volume : 0f;
                }
                else wanted = _volume * AmbienceRules.Inside(_region, ear, _fade);
                if (covered) wanted *= _underRoof;
            }
            _source.volume = Mathf.MoveTowards(_source.volume, wanted, FADE_PER_SECOND * _volume * Time.unscaledDeltaTime);
            bool heard = _source.volume > SILENT;
            if (heard && !_source.isPlaying) _source.Play();
            else if (!heard && wanted <= 0f && _source.isPlaying) { _source.Stop(); _placed = false; }
            if (wanted > 0f && !_source.isPlaying) { _source.time = Random.value * _clip.length * 0.9f; _source.Play(); }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.8f, 1f);
            if (!IsPath) { Gizmos.DrawWireCube(_region.center, _region.size); return; }
            for (int i = 1; i < _path.Length; i++) Gizmos.DrawLine(transform.TransformPoint(_path[i - 1]), transform.TransformPoint(_path[i]));
        }
    }
}
