namespace Game.Combat
{
    /// <summary>Phase of the parry slow-mo: waiting for the parry freeze to end, held slow, easing back, or off.</summary>
    public enum SlowMotionPhase { Idle, Waiting, Slow, Recovering }

    /// <summary>
    /// Timeline of the perfect-parry slow-mo (spec-perfect-parry-moment), advanced on unscaled seconds. Waits
    /// <c>delay</c> (the parry freeze, at normal speed), holds <c>scale</c> for <c>hold</c>, then eases back to 1 over
    /// <c>recover</c>. Leftover time carries across phases inside one tick. No MonoBehaviour — <c>SlowMotionRulesTests</c>.
    /// </summary>
    public sealed class SlowMotionTimeline
    {
        private float _delayLeft;
        private float _holdLeft;
        private float _recoverElapsed;
        private float _scale = 1f;
        private float _hold;
        private float _recover;

        public SlowMotionPhase Phase { get; private set; } = SlowMotionPhase.Idle;

        /// <summary>True from the request until the ease back ends (waiting included).</summary>
        public bool IsActive => Phase != SlowMotionPhase.Idle;

        /// <summary>True once time is slowed (held or easing back) — the owner writes <see cref="Scale"/> then.</summary>
        public bool IsSlowing => Phase == SlowMotionPhase.Slow || Phase == SlowMotionPhase.Recovering;

        /// <summary>Wanted time scale now: 1 while idle or waiting, <c>scale</c> while held, eased toward 1 while recovering.</summary>
        public float Scale
        {
            get
            {
                switch (Phase)
                {
                    case SlowMotionPhase.Slow: return _scale;
                    case SlowMotionPhase.Recovering:
                        float t = _recover > 0f ? Clamp01(_recoverElapsed / _recover) : 1f;
                        float eased = t * t * (3f - 2f * t); // smoothstep
                        return _scale + (1f - _scale) * eased;
                    default: return 1f;
                }
            }
        }

        /// <summary>
        /// Requests a slow-mo. Idle or waiting: (re)starts with the new delay. Already slowed: the hold restarts now at the
        /// new scale, no delay (time is already slow). Nothing to play (hold and recover 0) → ignored, a running slow-mo is
        /// left untouched. The scale is clamped to [<see cref="SlowMotionRules.MIN_SCALE"/>, 1]: 0 would read as a pause.
        /// </summary>
        public void Start(float delay, float scale, float hold, float recover)
        {
            if (hold <= 0f && recover <= 0f) return;
            _scale = Clamp(scale, SlowMotionRules.MIN_SCALE, 1f);
            _hold = hold > 0f ? hold : 0f;
            _recover = recover > 0f ? recover : 0f;

            if (IsSlowing)
            {
                EnterSlow(0f);
                return;
            }
            _delayLeft = delay > 0f ? delay : 0f;
            Phase = SlowMotionPhase.Waiting;
            if (_delayLeft <= 0f) EnterSlow(0f);
        }

        /// <summary>Advances by <paramref name="unscaledDeltaTime"/> real seconds.</summary>
        public void Tick(float unscaledDeltaTime)
        {
            float dt = unscaledDeltaTime > 0f ? unscaledDeltaTime : 0f;
            if (Phase == SlowMotionPhase.Waiting)
            {
                _delayLeft -= dt;
                if (_delayLeft > 0f) return;
                EnterSlow(-_delayLeft);
                return;
            }
            Advance(dt);
        }

        /// <summary>Stops at once (abort / cancel); <see cref="Scale"/> reads 1.</summary>
        public void Cancel() => Phase = SlowMotionPhase.Idle;

        private void EnterSlow(float carry)
        {
            Phase = SlowMotionPhase.Slow;
            _holdLeft = _hold;
            _recoverElapsed = 0f;
            Advance(carry);
        }

        private void Advance(float dt)
        {
            if (Phase == SlowMotionPhase.Slow)
            {
                _holdLeft -= dt;
                if (_holdLeft > 0f) return;
                dt = -_holdLeft;
                Phase = SlowMotionPhase.Recovering;
                _recoverElapsed = 0f;
            }
            if (Phase != SlowMotionPhase.Recovering) return;
            _recoverElapsed += dt;
            if (_recoverElapsed >= _recover) Phase = SlowMotionPhase.Idle;
        }

        private static float Clamp01(float v) => Clamp(v, 0f, 1f);
        private static float Clamp(float v, float min, float max) => v < min ? min : v > max ? max : v;
    }

    /// <summary>Pure checks of the parry slow-mo's <c>Time.timeScale</c> ownership and colour pulse.</summary>
    public static class SlowMotionRules
    {
        /// <summary>Tolerance of the time-scale comparisons (values are written and read back as floats).</summary>
        public const float SCALE_EPSILON = 1e-4f;

        /// <summary>
        /// Longest real-time step the timeline takes per frame (s): a hitch on the parry frame (sparks, SFX, first post pass)
        /// or an alt-tab must not swallow the freeze wait and the hold in one tick.
        /// </summary>
        public const float MAX_TICK = 0.05f;

        /// <summary>Lowest slow-mo scale: never 0, which the ownership check would mistake for a pause.</summary>
        public const float MIN_SCALE = 0.05f;

        /// <summary>
        /// Per-frame gate of the slow-mo owner, checked before it ticks. <paramref name="owned"/> = it already wrote
        /// timeScale for this slow-mo. Owned and timeScale changed by someone else (pause 0 / load 1), or not owned yet and
        /// time not at normal speed (paused while waiting on the freeze) → stop without writing timeScale.
        /// </summary>
        public static bool MustAbort(bool owned, float current, float lastWritten) =>
            owned ? !OwnsTimeScale(current, lastWritten) : !IsNormalTimeScale(current);

        /// <summary>
        /// The slow-mo still owns <c>Time.timeScale</c> when it reads what the slow-mo last wrote; anything else means a
        /// pause screen (0) or a load (1) took over, and the slow-mo must stop without writing.
        /// </summary>
        public static bool OwnsTimeScale(float current, float lastWritten) => Abs(current - lastWritten) <= SCALE_EPSILON;

        /// <summary>The slow-mo may only start (or keep waiting) at normal speed — never on top of a pause.</summary>
        public static bool IsNormalTimeScale(float current) => Abs(current - 1f) <= SCALE_EPSILON;

        /// <summary>Volume weight of the colour pulse: <paramref name="maxWeight"/> at the slow scale, 0 at normal speed.</summary>
        public static float PulseWeight(float currentScale, float slowScale, float maxWeight)
        {
            if (slowScale >= 1f || maxWeight <= 0f) return 0f;
            float t = (1f - currentScale) / (1f - slowScale);
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return t * (maxWeight > 1f ? 1f : maxWeight);
        }

        private static float Abs(float v) => v < 0f ? -v : v;
    }
}
