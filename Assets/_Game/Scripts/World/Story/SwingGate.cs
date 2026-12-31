using System.Collections;
using Game.Audio;
using Game.Core;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Two gate leaves a story sequence opens and shuts (the mountain pass: the passage and the stone bridge). Each leaf turns around its
    /// own pivot. Nothing for the player to use. Not saved: its sequence sets it again on a load.
    /// </summary>
    public class SwingGate : MonoBehaviour
    {
        [SerializeField] private Transform _left;
        [SerializeField] private Transform _right;
        [Tooltip("Degrees each leaf turns from shut to open: the left one by this, the right one by its opposite.")]
        [SerializeField] private float _openAngle = 100f;
        [SerializeField, Min(0.1f)] private float _seconds = 2.5f;
        [SerializeField] private bool _openAtStart;

        [Header("Sound")]
        [Tooltip("Heard when the gate begins to move.")]
        [SerializeField] private SoundCueSO _swingCue;
        [SerializeField] private GameEventSO_SfxRequest _onSfxRequested;

        private Quaternion _leftShut, _rightShut;
        private float _open;        // 0 shut, 1 open
        private bool _ready;

        public bool IsOpen { get; private set; }

        private void Awake() => Prepare();

        private void Prepare()
        {
            if (_ready) return;
            _ready = true;
            if (_left != null) _leftShut = _left.localRotation;
            if (_right != null) _rightShut = _right.localRotation;
            Set(_openAtStart, true);
        }

        public void Set(bool open, bool snap)
        {
            Prepare();
            IsOpen = open;
            StopAllCoroutines();
            if (snap || !isActiveAndEnabled) Pose(open ? 1f : 0f);
            else StartCoroutine(Swing(open ? 1f : 0f));
        }

        private IEnumerator Swing(float to)
        {
            if (_swingCue != null && _onSfxRequested != null && !Mathf.Approximately(_open, to)) _onSfxRequested.Play(_swingCue, transform.position, this);
            while (!Mathf.Approximately(_open, to))
            {
                Pose(Mathf.MoveTowards(_open, to, Time.deltaTime / _seconds));
                yield return null;
            }
        }

        private void Pose(float open)
        {
            _open = open;
            float angle = Mathf.SmoothStep(0f, _openAngle, open);
            if (_left != null) _left.localRotation = _leftShut * Quaternion.Euler(0f, angle, 0f);
            if (_right != null) _right.localRotation = _rightShut * Quaternion.Euler(0f, -angle, 0f);
        }
    }
}
