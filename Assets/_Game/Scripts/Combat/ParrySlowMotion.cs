using Game.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Combat
{
    /// <summary>
    /// Global slow-mo + colour pulse of a perfect parry by the player (spec-perfect-parry-moment). On the Player root,
    /// triggered by <see cref="CombatImpactFeedback"/>. The only gameplay writer of <c>Time.timeScale</c> (the pause screens
    /// and the load write 0 / 1): it waits the parry freeze at normal speed, holds <c>slowMoScale</c>, eases back — all on
    /// unscaled time (<see cref="SlowMotionTimeline"/>).
    /// <para>Ownership: it writes only while <c>Time.timeScale</c> still reads what it last wrote. A pause (0) or a load (1)
    /// in between → it stops without touching <c>timeScale</c>. Every end path restores <c>fixedDeltaTime</c> and drops the
    /// pulse to 0; death, knockout, load start and disable end it at once (timeScale back to 1 if still owned).</para>
    /// </summary>
    public class ParrySlowMotion : MonoBehaviour
    {
        private const string TAG = "[Combat]";

        [SerializeField] private HitStopConfigSO _config;
        [Tooltip("Global Volume (vignette + desaturation) whose weight follows the slow-mo. Optional.")]
        [SerializeField] private Volume _pulseVolume;
        [SerializeField] private GameEventSO_Void _onPlayerDied;
        [SerializeField] private GameEventSO_Void _onPlayerKnockedOut;
        [SerializeField] private GameEventSO_Void _onLoadStarted;

        private readonly SlowMotionTimeline _timeline = new SlowMotionTimeline();
        private bool _owned;            // true once this component wrote timeScale (and fixedDeltaTime) for the running slow-mo
        private float _lastWritten = 1f;
        private float _baseFixedDeltaTime;
        private float _slowScale = 1f;  // scale of the running request, for the pulse weight

        /// <summary>True from the parry until the ease back ends.</summary>
        public bool IsActive => _timeline.IsActive;

        /// <summary>True while time is actually slowed by this component (held or easing back).</summary>
        public bool IsSlowing => _owned && _timeline.IsSlowing;

        private void Awake()
        {
            if (_config == null) GameLog.Warn(TAG, "ParrySlowMotion: HitStopConfigSO not assigned — no parry slow-mo");
            SetPulse(0f);
        }

        private void OnEnable()
        {
            if (_onPlayerDied != null) _onPlayerDied.AddListener(HandleCancelEvent);
            if (_onPlayerKnockedOut != null) _onPlayerKnockedOut.AddListener(HandleCancelEvent);
            if (_onLoadStarted != null) _onLoadStarted.AddListener(HandleCancelEvent);
        }

        private void OnDisable()
        {
            if (_onPlayerDied != null) _onPlayerDied.RemoveListener(HandleCancelEvent);
            if (_onPlayerKnockedOut != null) _onPlayerKnockedOut.RemoveListener(HandleCancelEvent);
            if (_onLoadStarted != null) _onLoadStarted.RemoveListener(HandleCancelEvent);
            Stop(restoreTimeScale: true);
        }

        /// <summary>
        /// Starts the slow-mo after <paramref name="delay"/> real seconds (the parry freeze). A parry during the slow-mo
        /// restarts the hold at once.
        /// </summary>
        public void Trigger(float delay)
        {
            if (_config == null || !_config.slowMoEnabled || !isActiveAndEnabled || IsLoading()) return;
            if (!_timeline.IsActive && !SlowMotionRules.IsNormalTimeScale(Time.timeScale))
            {
                GameLog.Info(TAG, $"Parry slow-mo skipped — timeScale is {Time.timeScale:F2}, not 1");
                return; // never over a pause or another time scale
            }
            _slowScale = _config.slowMoScale;
            _timeline.Start(delay, _config.slowMoScale, _config.slowMoHold, _config.slowMoRecover);
            if (_timeline.IsActive) GameLog.Info(TAG, $"Parry slow-mo requested (after {delay:F2}s)");
        }

        private void Update()
        {
            if (!_timeline.IsActive) return;

            // Someone else wrote timeScale (pause screen 0, load 1), or paused while waiting on the freeze: theirs now —
            // stop without writing it.
            if (SlowMotionRules.MustAbort(_owned, Time.timeScale, _lastWritten))
            {
                GameLog.Info(TAG, $"Parry slow-mo aborted — timeScale {Time.timeScale:F2} set elsewhere (pause / load)");
                Stop(restoreTimeScale: false);
                return;
            }

            // A load replaces the world: a slow-mo still waiting when it finishes must not slow the new one.
            if (IsLoading())
            {
                Stop(restoreTimeScale: true);
                return;
            }

            _timeline.Tick(Mathf.Min(Time.unscaledDeltaTime, SlowMotionRules.MAX_TICK));
            if (!_timeline.IsActive)
            {
                Stop(restoreTimeScale: true);
                return;
            }
            if (!_timeline.IsSlowing) return;

            if (!_owned)
            {
                _owned = true;
                _baseFixedDeltaTime = Time.fixedDeltaTime;
            }
            Apply(_timeline.Scale);
        }

        private void Apply(float scale)
        {
            Time.timeScale = scale;
            _lastWritten = Time.timeScale; // read back: compare later against what Unity stored
            if (_config != null && _config.scaleFixedDeltaTime) Time.fixedDeltaTime = _baseFixedDeltaTime * scale;
            float maxWeight = _config != null && _config.pulseEnabled ? _config.pulseMaxWeight : 0f;
            SetPulse(SlowMotionRules.PulseWeight(scale, _slowScale, maxWeight));
        }

        // Ends the slow-mo. timeScale goes back to 1 only when asked and still ours; fixedDeltaTime and the pulse always reset.
        private void Stop(bool restoreTimeScale)
        {
            _timeline.Cancel();
            if (_owned)
            {
                if (restoreTimeScale && SlowMotionRules.OwnsTimeScale(Time.timeScale, _lastWritten)) Time.timeScale = 1f;
                Time.fixedDeltaTime = _baseFixedDeltaTime;
                _owned = false;
            }
            _lastWritten = 1f;
            SetPulse(0f);
        }

        // The old region's NPCs keep swinging during the async load (timeScale 1).
        private static bool IsLoading() => SaveSystem.Instance != null && SaveSystem.Instance.IsLoading;

        private void HandleCancelEvent(bool _)
        {
            if (_timeline.IsActive) Stop(restoreTimeScale: true);
        }

        private void SetPulse(float weight)
        {
            if (_pulseVolume != null) _pulseVolume.weight = weight;
        }
    }
}
