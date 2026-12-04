using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Plays every combat hit effect from pools (spec-combat-hit-effects) — GO <c>VfxManager</c> in Core.unity. Gameplay
    /// never instantiates effects: it raises <c>OnHitEffectRequested</c> (<see cref="HitEffectRaiser"/>). One pool per
    /// <see cref="HitEffectKind"/>, made in <c>Awake</c>; when every instance is playing, the one started first is
    /// restarted. Requests beyond <see cref="HitEffectSetSO.cullDistance"/> from the main camera are dropped.
    /// </summary>
    public class HitEffectPlayer : MonoBehaviour
    {
        private const string TAG = "[HitEffects]";

        [SerializeField] private GameEventSO_HitEffectRequest _onHitEffectRequested;
        [SerializeField] private HitEffectSetSO _set;

        private readonly Dictionary<HitEffectKind, HitEffectInstance[]> _pools = new();
        private readonly HashSet<HitEffectKind> _warnedMissing = new();
        private Camera _camera;

        private void Awake()
        {
            if (_set == null)
            {
                GameLog.Warn(TAG, "No HitEffectSetSO assigned — no hit effects will play");
                return;
            }
            foreach (HitEffectKind kind in KINDS)
            {
                HitEffectInstance prefab = _set.PrefabFor(kind);
                if (prefab == null) continue;
                var pool = new HitEffectInstance[Mathf.Max(1, _set.poolSizePerEffect)];
                for (int i = 0; i < pool.Length; i++)
                {
                    pool[i] = Instantiate(prefab, transform);
                    pool[i].name = $"{prefab.name}_{i:00}";
                }
                _pools[kind] = pool;
            }
        }

        private static readonly HitEffectKind[] KINDS =
        {
            HitEffectKind.BluntFlesh, HitEffectKind.SlashFlesh, HitEffectKind.PierceFlesh,
            HitEffectKind.Sparks, HitEffectKind.PerfectSparks, HitEffectKind.Thud,
        };

        private void OnEnable()
        {
            if (_onHitEffectRequested == null)
            {
                GameLog.Warn(TAG, "OnHitEffectRequested channel not assigned — no hit effects will play");
                return;
            }
            _onHitEffectRequested.AddListener(HandleHitEffectRequested);
        }

        private void OnDisable()
        {
            if (_onHitEffectRequested != null) _onHitEffectRequested.RemoveListener(HandleHitEffectRequested);
        }

        private void HandleHitEffectRequested(HitEffectRequest request)
        {
            if (_set == null || request.Kind == HitEffectKind.None) return;
            if (!_pools.TryGetValue(request.Kind, out HitEffectInstance[] pool))
            {
                if (_warnedMissing.Add(request.Kind)) GameLog.Warn(TAG, $"No prefab for hit effect {request.Kind} — skipped");
                return;
            }
            if (IsCulled(request.Position)) return;

            HitEffectInstance instance = PickInstance(pool);
            if (instance == null) return;
            Color tint = HitEffectRules.TintFor(request.Kind, request.Blood, _set.defaultBloodColor);
            instance.Play(request.Position, request.Direction, tint);
        }

        private bool IsCulled(Vector3 position)
        {
            if (_camera == null || !_camera.isActiveAndEnabled)
                _camera = Camera.main; // re-resolved only when lost (scene / player reload)
            if (_camera == null) return false;
            float max = _set.cullDistance;
            return (position - _camera.transform.position).sqrMagnitude > max * max;
        }

        // First idle instance, else the one started first.
        private static HitEffectInstance PickInstance(HitEffectInstance[] pool)
        {
            HitEffectInstance oldest = null;
            foreach (HitEffectInstance instance in pool)
            {
                if (instance == null) continue;
                if (!instance.IsPlaying) return instance;
                if (oldest == null || instance.StartedAt < oldest.StartedAt) oldest = instance;
            }
            return oldest;
        }
    }
}
