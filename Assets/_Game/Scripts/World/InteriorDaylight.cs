using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.World
{
    /// <summary>
    /// The daylight of a building's inside, which the sun's shadow keeps dark: cool lights at its doors and windows, up by
    /// day from the world clock, and the weight of its look volume (more open by day than at night). The look comes in over a
    /// moment, like an eye getting used to the dark, and only once the camera is inside. Each light goes out when the
    /// camera is far from it: shadowed lights are the cost of this, and walls hide most of them. Without a clock it stays as at night.
    /// </summary>
    public class InteriorDaylight : MonoBehaviour
    {
        private const string TAG = "[InteriorDaylight]";
        private const float FADE = 3f;   // m, over which a light comes up as the camera nears
        private const float JUMP = 4f;   // m in one frame: a load, a teleport or a cut, with nothing to ease from

        [SerializeField] private DayNightConfigSO _config;

        [Tooltip("The building's look: its weight follows the hour.")]
        [SerializeField] private Volume _volume;
        [SerializeField] private Light[] _lights;

        [Tooltip("Weight of the look at night: the eye opens less, so that lamps and fires lead.")]
        [Range(0f, 1f)] [SerializeField] private float _nightWeight = 0.45f;

        [Tooltip("Seconds the look takes to come in after the camera enters, or to go once it is out. 0 = at once.")]
        [SerializeField] private float _adaptSeconds = 1.8f;

        [Tooltip("Metres past its own range from which a light is off.")]
        [SerializeField] private float _margin = 6f;

        private Camera _view;
        private BoxCollider _room;
        private Vector3 _lastEye;
        private bool _seen;
        private bool _inside;
        private float _adapted;
        private float[] _full;
        private bool _loggedNoClock;

        // The eye is one for every room: how used to the dark the rooms have made it, this frame and the one before.
        private static int s_frame;
        private static float s_eye, s_eyeBefore;

        /// <summary>The look's weight: <paramref name="night"/> at night, 1 in full day.</summary>
        public static float Weight(float daylight, float night) => Mathf.Lerp(night, 1f, daylight);

        /// <summary>How far the eye is used to the room, 0..1: toward 1 inside and 0 outside, at once after a jump.</summary>
        public static float Adapt(float adapted, bool inside, bool jumped, float deltaTime, float seconds)
        {
            float target = inside ? 1f : 0f;
            return jumped || seconds <= 0f ? target : Mathf.MoveTowards(adapted, target, deltaTime / seconds);
        }

        /// <summary>1 near the light, down to 0 at <paramref name="reach"/> over its last metres.</summary>
        public static float Nearness(float distance, float reach) => Mathf.Clamp01((reach - distance) / FADE);

        private void Awake()
        {
            bool ready = _config != null && _volume != null && _lights != null
                && DayNightMath.IsValidDay(_config.sunriseHour, _config.sunsetHour);
            if (_lights != null)
            {
                _full = new float[_lights.Length];
                for (int i = 0; i < _lights.Length; i++)
                    if (_lights[i] != null) _full[i] = _lights[i].intensity;
            }
            LightsOff();
            if (_volume != null)
            {
                _volume.weight = 0f;
                _volume.TryGetComponent(out _room);
            }
            if (ready) return;
            GameLog.Error(TAG, $"{name}: needs a volume, its lights and a valid day/night config — disabled.");
            enabled = false;
        }

        private void Update()
        {
            GameClock clock = GameClock.Active;
            if (clock == null && !_loggedNoClock)
            {
                GameLog.Info(TAG, $"{name}: no GameClock loaded — staying as at night");
                _loggedNoClock = true;
            }
            float daylight = clock == null
                ? 0f
                : DayNightMath.Daylight(DayNightMath.HourOfDay(clock.Now), _config.sunriseHour, _config.sunsetHour, _config.twilightHours);
            if (_view == null) _view = Camera.main; // the camera lives in Core, so it can load after this
            if (_view != null)
            {
                Vector3 at = _view.transform.position;
                bool jumped = !_seen || (at - _lastEye).sqrMagnitude > JUMP * JUMP;
                _seen = true;
                _lastEye = at;
                bool inside = IsInside(at);
                float eyeBefore = EyeBefore();
                // From a room to the next the eye stays used to the dark: no dip while one look goes and the other comes.
                if (inside && !_inside) _adapted = Mathf.Max(_adapted, eyeBefore);
                _inside = inside;
                _adapted = Adapt(_adapted, inside, jumped, Time.deltaTime, _adaptSeconds);
                if (_room != null) s_eye = Mathf.Max(s_eye, _adapted);
            }
            _volume.weight = Weight(daylight, _nightWeight) * _adapted;

            if (daylight <= 0f || _view == null)
            {
                LightsOff();
                return;
            }
            Vector3 eye = _view.transform.position;
            for (int i = 0; i < _lights.Length; i++)
            {
                Light light = _lights[i];
                if (light == null) continue;
                float level = daylight * Nearness(Vector3.Distance(eye, light.transform.position), light.range + _margin);
                light.enabled = level > 0f;
                light.intensity = _full[i] * level;
            }
        }

        private static float EyeBefore()
        {
            if (Time.frameCount == s_frame) return s_eyeBefore;
            s_eyeBefore = Time.frameCount == s_frame + 1 ? s_eye : 0f;
            s_eye = 0f;
            s_frame = Time.frameCount;
            return s_eyeBefore;
        }

        private bool IsInside(Vector3 point)
        {
            if (_room == null) return true; // no box to be out of: the volume's own shape decides
            Vector3 local = _room.transform.InverseTransformPoint(point) - _room.center;
            Vector3 half = _room.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        private void LightsOff()
        {
            if (_lights == null) return;
            foreach (Light light in _lights)
                if (light != null) light.enabled = false;
        }
    }
}
