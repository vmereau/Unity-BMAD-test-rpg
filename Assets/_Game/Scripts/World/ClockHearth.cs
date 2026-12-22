using Game.Core;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// A hearth that burns while someone works at it and is banked to embers the rest of the time, from the world clock. Polls
    /// <see cref="GameClock.Active"/> like <see cref="ClockNightLight"/> (region scenes can't reference Core), so sleep skips
    /// and loads follow on the next frame. Stays out without a clock.
    /// </summary>
    public class ClockHearth : MonoBehaviour
    {
        private const string TAG = "[ClockHearth]";
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Light _light;
        [Tooltip("The glow lying on the coals.")]
        [SerializeField] private Renderer _glow;

        [Tooltip("The fire is worked up from this hour to the end hour, the same day.")]
        [SerializeField, Range(0f, 23.99f)] private float _startHour = 6f;
        [SerializeField, Range(0f, 23.99f)] private float _endHour = 21f;
        [Tooltip("Hours the fire takes to catch after the start hour, and to die down before the end hour.")]
        [SerializeField, Min(0f)] private float _rampHours = 0.5f;

        [Header("At work")]
        [SerializeField] private Color _fireColor = new Color(1f, 0.6f, 0.32f);
        [SerializeField, Min(0f)] private float _fireIntensity = 9f;
        [ColorUsage(true, true)]
        [SerializeField] private Color _fireGlow = Color.white;

        [Header("Banked")]
        [SerializeField] private Color _emberColor = new Color(1f, 0.38f, 0.14f);
        [SerializeField, Min(0f)] private float _emberIntensity = 4.5f;
        [ColorUsage(true, true)]
        [SerializeField] private Color _emberGlow = Color.gray;

        private MaterialPropertyBlock _block;
        private float _level = -1f;
        private bool _out;
        private bool _loggedNoClock;

        /// <summary>1 while worked, 0 banked, ramping inside the working hours. Hours are floats in [0, 24), start before end.</summary>
        public static float WorkLevel(float hour, float startHour, float endHour, float rampHours) =>
            DayNightMath.Daylight(hour, startHour, endHour, rampHours);

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            PutOut();
            if (_light != null && _startHour < _endHour) return;
            GameLog.Error(TAG, $"{name}: needs a light, and a start hour before the end hour — disabled.");
            enabled = false;
        }

        private void Update()
        {
            GameClock clock = GameClock.Active;
            if (clock == null)
            {
                if (!_loggedNoClock) GameLog.Info(TAG, $"{name}: no GameClock loaded — staying out");
                _loggedNoClock = true;
                PutOut();
                return;
            }
            Apply(WorkLevel(DayNightMath.HourOfDay(clock.Now), _startHour, _endHour, _rampHours));
        }

        private void OnDisable() => PutOut();

        private void Apply(float level)
        {
            if (!_out && Mathf.Approximately(level, _level)) return;
            _out = false;
            _level = level;
            _light.enabled = true;
            _light.color = Color.Lerp(_emberColor, _fireColor, level);
            _light.intensity = Mathf.Lerp(_emberIntensity, _fireIntensity, level);
            if (_glow == null) return;
            _block.SetColor(BaseColor, Color.Lerp(_emberGlow, _fireGlow, level));
            _glow.SetPropertyBlock(_block);
            _glow.enabled = true;
        }

        private void PutOut()
        {
            if (_out) return;
            _out = true;
            if (_light != null) _light.enabled = false;
            if (_glow != null) _glow.enabled = false;
        }
    }
}
