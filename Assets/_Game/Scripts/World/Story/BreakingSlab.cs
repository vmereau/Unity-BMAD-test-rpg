using System.Collections;
using System.Collections.Generic;
using Game.Audio;
using Game.Core;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// A loose stone that gives way (the rock on the broken ledge of the mountain pass): it drops when <see cref="Break"/> is called, or a moment
    /// after the player steps into its trigger. Not saved: the sequence that owns it puts it back broken with <see cref="SetBroken"/>.
    /// </summary>
    public class BreakingSlab : MonoBehaviour
    {
        private const string TAG = "[BreakingSlab]";

        [Tooltip("The stone that falls, with its colliders.")]
        [SerializeField] private Transform _slab;
        [Tooltip("Seconds the slab holds under the player.")]
        [SerializeField, Min(0f)] private float _holds = 0.35f;
        [Tooltip("Metres it falls before it is gone, when it has no way down.")]
        [SerializeField, Min(1f)] private float _drop = 66f;
        [Tooltip("Where it goes: the first ground straight under it, then the points it tumbles over. Empty = straight down.")]
        [SerializeField] private List<Transform> _wayDown = new List<Transform>();
        [SerializeField] private Vector3 _tumble = new Vector3(35f, 0f, 12f);

        [Header("Sound")]
        [SerializeField] private SoundCueSO _breakCue;
        [Tooltip("Heard when it reaches the bottom.")]
        [SerializeField] private SoundCueSO _landCue;
        [SerializeField] private GameEventSO_SfxRequest _onSfxRequested;

        public bool IsBroken { get; private set; }

        private void Awake()
        {
            if (_slab == null) GameLog.Error(TAG, $"{name}: no slab: it never breaks");
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsBroken || !IsPlayer(other)) return;
            StartCoroutine(Fall(_holds));
        }

        private static bool IsPlayer(Collider other)
        {
            AI.FactionMember player = AI.TargetRegistry.Player;
            return player != null && other.transform.root == player.Transform.root;
        }

        public void Break()
        {
            if (!IsBroken && _slab != null) StartCoroutine(Fall(0f));
        }

        /// <summary>Whole or gone, at once (region load).</summary>
        public void SetBroken(bool broken)
        {
            StopAllCoroutines();
            IsBroken = broken;
            if (_slab == null) return;
            SetSolid(true);
            _slab.gameObject.SetActive(!broken);
        }

        private void SetSolid(bool solid)
        {
            foreach (Collider body in _slab.GetComponentsInChildren<Collider>(true)) body.enabled = solid;
        }

        private IEnumerator Fall(float after)
        {
            IsBroken = true;
            if (after > 0f) yield return new WaitForSeconds(after);
            GameLog.Info(TAG, $"{name} gives way");
            Play(_breakCue);
            SetSolid(false);    // tumbling against somebody's feet it would count as ground and cut a deadly fall in two harmless ones
            Vector3 from = _slab.position;
            Quaternion facing = _slab.rotation;
            var way = new List<Vector3> { from };
            foreach (Transform point in _wayDown) if (point != null) way.Add(point.position);
            if (way.Count == 1) way.Add(from + Vector3.down * _drop);
            for (float t = 0f; PassOpeningRules.FallAlong(way, t, out Vector3 at); t += Time.deltaTime)
            {
                _slab.SetPositionAndRotation(at, facing * Quaternion.Euler(_tumble * t));
                yield return null;
            }
            Play(_landCue);
            _slab.gameObject.SetActive(false);
            _slab.SetPositionAndRotation(from, facing);
            SetSolid(true);
        }

        private void Play(SoundCueSO cue)
        {
            if (cue != null && _onSfxRequested != null) _onSfxRequested.Play(cue, _slab.position, this);
        }
    }
}
