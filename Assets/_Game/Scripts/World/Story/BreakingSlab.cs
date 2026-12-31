using System.Collections;
using Game.Audio;
using Game.Core;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// A cracked bridge slab that gives way (the old bridge of the mountain pass): it drops when <see cref="Break"/> is called, or a moment
    /// after the player steps into its trigger. Not saved: the sequence that owns it puts it back broken with <see cref="SetBroken"/>.
    /// </summary>
    public class BreakingSlab : MonoBehaviour
    {
        private const string TAG = "[BreakingSlab]";

        [Tooltip("The stone that falls, with its colliders.")]
        [SerializeField] private Transform _slab;
        [Tooltip("Seconds the slab holds under the player.")]
        [SerializeField, Min(0f)] private float _holds = 0.35f;
        [Tooltip("Metres it falls before it is gone.")]
        [SerializeField, Min(1f)] private float _drop = 66f;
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
            if (_slab != null) _slab.gameObject.SetActive(!broken);
        }

        private IEnumerator Fall(float after)
        {
            IsBroken = true;
            if (after > 0f) yield return new WaitForSeconds(after);
            GameLog.Info(TAG, $"{name} gives way");
            Play(_breakCue);
            Vector3 from = _slab.position;
            Quaternion facing = _slab.rotation;
            for (float t = 0f; ; t += Time.deltaTime)
            {
                float fallen = PassOpeningRules.Fallen(t);
                if (fallen >= _drop) break;
                _slab.SetPositionAndRotation(from + Vector3.down * fallen, facing * Quaternion.Euler(_tumble * t));
                yield return null;
            }
            Play(_landCue);
            _slab.gameObject.SetActive(false);
            _slab.SetPositionAndRotation(from, facing);
        }

        private void Play(SoundCueSO cue)
        {
            if (cue != null && _onSfxRequested != null) _onSfxRequested.Play(cue, _slab.position, this);
        }
    }
}
