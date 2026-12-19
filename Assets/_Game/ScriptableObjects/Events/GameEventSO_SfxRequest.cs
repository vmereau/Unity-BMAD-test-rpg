using Game.Audio;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Request to play a one-shot sound effect at a world position (ignored by 2D cues). <see cref="emitter"/> (optional)
    /// is who made the sound: a cue's cooldown then counts per emitter (two fighters' swings both play). Requests without
    /// one share a single cooldown with each other, never with emitter requests (<c>SfxCooldowns</c>).
    /// </summary>
    [System.Serializable]
    public struct SfxRequest
    {
        public SoundCueSO cue;
        public Vector3 position;
        public Object emitter;

        public SfxRequest(SoundCueSO cue, Vector3 position, Object emitter = null)
        {
            this.cue = cue;
            this.position = position;
            this.emitter = emitter;
        }
    }

    [CreateAssetMenu(menuName = "Game/Events/Sfx Request", fileName = "NewSfxRequestEvent")]
    public class GameEventSO_SfxRequest : GameEventSO<SfxRequest>
    {
        /// <summary>
        /// Raises a request when <paramref name="cue"/> is set — null cues (optional sounds) are skipped. Pass
        /// <paramref name="emitter"/> for a sound several actors make at once (swings, grunts): its cooldown is then theirs alone.
        /// </summary>
        public void Play(SoundCueSO cue, Vector3 position, Object emitter = null)
        {
            if (cue == null) return;
            Raise(new SfxRequest(cue, position, emitter));
        }
    }
}
