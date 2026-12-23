using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.World
{
    /// <summary>
    /// The daylight of a building's inside, which the sun's shadow keeps dark: cool lights at its doors and windows, up by
    /// day from the world clock, and the weight of its look volume (more open by day than at night). Each light goes out when the
    /// camera is far from it: shadowed lights are the cost of this, and walls hide most of them. Without a clock it stays as at night.
    /// </summary>
    public class InteriorDaylight : MonoBehaviour
    {
        private const string TAG = "[InteriorDaylight]";
        private const float FADE = 3f;   // m, over which a light comes up as the camera nears

        [SerializeField] private DayNightConfigSO _config;

        [Tooltip("The building's look: its weight follows the hour.")]
        [SerializeField] private Volume _volume;
        [SerializeField] private Light[] _lights;

        [Tooltip("Weight of the look at night: the eye opens less, so that lamps and fires lead.")]
        [Range(0f, 1f)] [SerializeField] private float _nightWeight = 0.45f;

        [Tooltip("Metres past its own range from which a light is off.")]
        [SerializeField] private float _margin = 6f;

        private Camera _view;
        private float[] _full;
        private bool _loggedNoClock;

        /// <summary>The look's weight: <paramref name="night"/> at night, 1 in full day.</summary>
        public static float Weight(float daylight, float night) => Mathf.Lerp(night, 1f, daylight);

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
            if (_volume != null) _volume.weight = _nightWeight;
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
            _volume.weight = Weight(daylight, _nightWeight);

            if (_view == null) _view = Camera.main; // the camera lives in Core, so it can load after this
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

        private void LightsOff()
        {
            if (_lights == null) return;
            foreach (Light light in _lights)
                if (light != null) light.enabled = false;
        }
    }
}
