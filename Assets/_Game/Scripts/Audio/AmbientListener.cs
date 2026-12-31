using UnityEngine;

namespace Game.Audio
{
    /// <summary>Where the ambience is heard from, and whether something stands over it: found once for every loop and call of the scene.</summary>
    internal static class AmbientListener
    {
        private const float CHECK_SECONDS = 0.4f, COVER_HEIGHT = 14f;
        private static readonly RaycastHit[] s_hits = new RaycastHit[8];

        private static AudioListener _listener;
        private static float _checkedAt = -1f, _cover;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            _listener = null;
            _checkedAt = -1f;
            _cover = 0f;
        }

        public static bool TryGet(out Vector3 position, out bool covered)
        {
            float now = Time.unscaledTime;
            if (now - _checkedAt > CHECK_SECONDS || _checkedAt < 0f)
            {
                _checkedAt = now;
                if (_listener == null || !_listener.isActiveAndEnabled) _listener = Object.FindAnyObjectByType<AudioListener>();
                if (_listener != null) _cover = Cover(_listener.transform.position);
            }
            position = _listener != null ? _listener.transform.position : Vector3.zero;
            covered = _cover > 0.5f;
            return _listener != null;
        }

        // Under a roof, in a cellar or the cave: three rays up, so one branch or beam doesn't count.
        private static float Cover(Vector3 at)
        {
            int hits = 0;
            for (int i = 0; i < 3; i++)
            {
                Vector3 from = at + Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 0.6f;
                if (Physics.RaycastNonAlloc(from, Vector3.up, s_hits, COVER_HEIGHT, 1, QueryTriggerInteraction.Ignore) > 0) hits++;
            }
            return hits / 3f;
        }
    }
}
