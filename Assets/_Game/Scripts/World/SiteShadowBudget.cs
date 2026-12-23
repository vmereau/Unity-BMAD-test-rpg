using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Keeps the region's lamps within URP's additional-light shadow atlas: only the nearest lit ones cast shadows. Past the
    /// atlas URP drops shadow maps by itself, at random, and warns each time. A lamp that loses its shadow keeps its light, and
    /// the shadow fades rather than pops. One per region scene; it reads that scene's lights once, at start.
    /// </summary>
    public class SiteShadowBudget : MonoBehaviour
    {
        private const string TAG = "[SiteShadowBudget]";
        /// <summary>Shadow maps of a point light (its cube's faces) and of a spot.</summary>
        public const int POINT_MAPS = 6, SPOT_MAPS = 1;

        [Tooltip("Shadow maps the region's lights may use, at the Medium tier (512 px). PC_RPAsset's 4096 atlas holds 64, and the "
            + "player's torch takes 24 (six maps at 1024 px).")]
        [SerializeField] private int _maps = 40;
        [Tooltip("Metres past its own range from which a light casts no shadow.")]
        [SerializeField] private float _reach = 30f;
        [Tooltip("Metres by which another light has to be nearer to take a shadow over, so that two don't swap back and forth.")]
        [SerializeField] private float _hold = 2f;
        [Tooltip("Seconds a shadow takes to come or go.")]
        [SerializeField] private float _fadeSeconds = 0.5f;
        [SerializeField] private float _checkSeconds = 0.25f;

        private Light[] _lights;
        private LightShadows[] _modes;
        private float[] _strengths;
        private int[] _costs;
        private float[] _distances;
        private bool[] _wanted, _casting;
        private Camera _view;
        private float _nextCheck;

        /// <summary>
        /// Marks in <paramref name="wanted"/> the nearest lights whose maps fit in <paramref name="budget"/>. A distance is
        /// measured from the light's reach; infinity leaves the light out. A light that doesn't fit is passed over, not the end.
        /// </summary>
        public static void Choose(IReadOnlyList<float> distances, IReadOnlyList<int> costs, int budget, bool[] wanted)
        {
            for (int i = 0; i < wanted.Length; i++) wanted[i] = false;
            int left = budget;
            float past = float.NegativeInfinity;
            int pastIndex = -1;
            while (left > 0)
            {
                // the next one out, equal distances in list order: no sort, so nothing is allocated
                int next = -1;
                for (int i = 0; i < distances.Count; i++)
                {
                    float d = distances[i];
                    if (float.IsPositiveInfinity(d) || d < past || (d == past && i <= pastIndex)) continue;
                    if (next < 0 || d < distances[next]) next = i;
                }
                if (next < 0) return;
                past = distances[next];
                pastIndex = next;
                if (costs[next] > left) continue;
                wanted[next] = true;
                left -= costs[next];
            }
        }

        /// <summary>
        /// A light's place in the ranking: metres past its range, less <paramref name="hold"/> while it casts, so it is
        /// neither swapped nor dropped at the edge of <paramref name="reach"/> on a step to and fro. Infinity past the reach.
        /// </summary>
        public static float RankDistance(float distance, float range, bool casting, float reach, float hold)
        {
            float past = distance - range - (casting ? hold : 0f);
            return past > reach ? float.PositiveInfinity : past;
        }

        private void Start()
        {
            var lights = new List<Light>();
            foreach (Light light in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (light.gameObject.scene == gameObject.scene && light.type != LightType.Directional && light.shadows != LightShadows.None)
                    lights.Add(light);
            _lights = lights.ToArray();
            int count = _lights.Length;
            _modes = new LightShadows[count];
            _strengths = new float[count];
            _costs = new int[count];
            _distances = new float[count];
            _wanted = new bool[count];
            _casting = new bool[count];
            for (int i = 0; i < count; i++)
            {
                _modes[i] = _lights[i].shadows;
                _strengths[i] = _lights[i].shadowStrength;
                _costs[i] = _lights[i].type == LightType.Point ? POINT_MAPS : SPOT_MAPS;
                _lights[i].shadows = LightShadows.None;
                _lights[i].shadowStrength = 0f;
            }
            GameLog.Info(TAG, $"{count} shadowed lights share {_maps} shadow maps");
        }

        private void LateUpdate()
        {
            if (_view == null) _view = Camera.main; // the camera lives in Core, so it can load after this
            if (_view == null) return;
            if (Time.unscaledTime >= _nextCheck)
            {
                _nextCheck = Time.unscaledTime + _checkSeconds;
                Rank(_view.transform.position);
            }
            Fade(_fadeSeconds > 0f ? Time.unscaledDeltaTime / _fadeSeconds : 1f);
        }

        private void Rank(Vector3 eye)
        {
            for (int i = 0; i < _lights.Length; i++)
            {
                Light light = _lights[i];
                _distances[i] = float.PositiveInfinity;
                if (light == null || !light.isActiveAndEnabled) continue;
                _distances[i] = RankDistance(Vector3.Distance(eye, light.transform.position), light.range, _casting[i], _reach, _hold);
            }
            Choose(_distances, _costs, _maps, _wanted);
        }

        private void Fade(float step)
        {
            // a shadow on its way out still holds its maps: a new one waits until they are free
            int used = 0;
            for (int i = 0; i < _lights.Length; i++)
            {
                if (!_casting[i]) continue;
                Light light = _lights[i];
                bool lit = light != null && light.isActiveAndEnabled;
                if (lit) light.shadowStrength = Mathf.MoveTowards(light.shadowStrength, _wanted[i] ? _strengths[i] : 0f, step);
                if (lit && (_wanted[i] || light.shadowStrength > 0f))
                {
                    used += _costs[i];
                    continue;
                }
                _casting[i] = false;
                if (light == null) continue;
                light.shadows = LightShadows.None;
                light.shadowStrength = 0f;
            }
            for (int i = 0; i < _lights.Length; i++)
            {
                if (!_wanted[i] || _casting[i] || used + _costs[i] > _maps || _lights[i] == null) continue;
                _casting[i] = true;
                _lights[i].shadows = _modes[i];
                used += _costs[i];
            }
        }
    }
}
