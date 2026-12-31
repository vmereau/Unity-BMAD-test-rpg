using Game.Core;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// Now and then, a sound from somewhere round the listener: a small bird, an owl at night, stones coming loose. Only inside its box and its
    /// hours, never under a roof. Goes through <c>OnSfxRequested</c>; nothing stands where it comes from.
    /// </summary>
    public class AmbientCalls : MonoBehaviour
    {
        [SerializeField] private SoundCueSO _cue;
        [SerializeField] private GameEventSO_SfxRequest _onSfxRequested;
        [Tooltip("World box where it can be heard. Zero size: everywhere.")]
        [SerializeField] private Bounds _region;
        [Tooltip("Hours of the day, may pass midnight (21 to 4). Equal: always.")]
        [SerializeField] private Vector2 _hours;
        [SerializeField] private Vector2 _seconds = new Vector2(15f, 50f);
        [Tooltip("How far from the listener (m), and how much higher.")]
        [SerializeField] private Vector2 _distance = new Vector2(12f, 30f);
        [SerializeField] private Vector2 _height = new Vector2(2f, 8f);

        private float _left;

        public SoundCueSO Cue => _cue;

        private void OnEnable() => _left = Random.Range(0.2f, 1f) * _seconds.y;

        private void Update()
        {
            _left -= Time.deltaTime;
            if (_left > 0f) return;
            _left = Random.Range(_seconds.x, Mathf.Max(_seconds.x, _seconds.y));
            if (_cue == null || _onSfxRequested == null || !AmbientListener.TryGet(out Vector3 ear, out bool covered) || covered) return;
            if (AmbienceRules.Inside(_region, ear, 0f) <= 0f) return;
            if (GameClock.Active != null && !AmbienceRules.InHours(DayNightMath.HourOfDay(GameClock.Active.Now), _hours.x, _hours.y)) return;
            Vector2 round = Random.insideUnitCircle.normalized * Random.Range(_distance.x, _distance.y);
            _onSfxRequested.Play(_cue, ear + new Vector3(round.x, Random.Range(_height.x, _height.y), round.y), this);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.4f);
            Gizmos.DrawWireCube(_region.center, _region.size);
        }
    }
}
