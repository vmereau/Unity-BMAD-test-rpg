using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Audio
{
    /// <summary>
    /// Mouth positions of the lip sync (Rhubarb's letters). Serialized by value inside <see cref="MouthTrack"/>: never
    /// renumber. Each one but <see cref="Rest"/> has a blend shape <c>Mouth_&lt;letter&gt;</c> on a speech-ready head.
    /// </summary>
    public enum MouthShape : byte
    {
        Rest = 0,
        /// <summary>Lips pressed: p, b, m.</summary>
        A = 1,
        /// <summary>Teeth together: most consonants, ee.</summary>
        B = 2,
        /// <summary>Open: e as in bet.</summary>
        C = 3,
        /// <summary>Wide open: a as in father.</summary>
        D = 4,
        /// <summary>Slightly rounded: aw, er.</summary>
        E = 5,
        /// <summary>Puckered: oo, w.</summary>
        F = 6,
        /// <summary>Teeth on the lower lip: f, v.</summary>
        G = 7,
        /// <summary>Tongue up: long l.</summary>
        H = 8,
    }

    /// <summary>
    /// When the mouth takes which position during one voice clip (spec-npc-talking-head-prototype). Stored on the take it
    /// was made from (<see cref="VoiceClip.mouth"/>), so a new take never plays the old one's. Packed in 3 bytes per
    /// change (hundredths of a second, position): a voice asset holds thousands of them.
    /// </summary>
    [Serializable]
    public class MouthTrack
    {
        private const int STRIDE = 3;
        private const int MAX_TIME = ushort.MaxValue; // ~11 minutes

        [SerializeField, HideInInspector] private byte[] _data = Array.Empty<byte>();

        public int Count => _data == null ? 0 : _data.Length / STRIDE;
        public bool IsEmpty => Count == 0;

        public float TimeAt(int index) => (_data[index * STRIDE] | (_data[index * STRIDE + 1] << 8)) / 100f;
        public MouthShape ShapeOf(int index) => (MouthShape)_data[index * STRIDE + 2];

        /// <summary>The position at <paramref name="time"/> seconds into the clip. Rest before the first change and on an empty track.</summary>
        public MouthShape ShapeAt(float time)
        {
            int low = 0, high = Count - 1, found = -1;
            while (low <= high)
            {
                int middle = (low + high) / 2;
                if (TimeAt(middle) <= time)
                {
                    found = middle;
                    low = middle + 1;
                }
                else high = middle - 1;
            }
            return found < 0 ? MouthShape.Rest : ShapeOf(found);
        }

        /// <summary>Builds a track from changes in time order.</summary>
        public static MouthTrack From(IReadOnlyList<(float time, MouthShape shape)> changes)
        {
            var data = new byte[changes.Count * STRIDE];
            for (int i = 0; i < changes.Count; i++)
            {
                int time = Mathf.Clamp(Mathf.RoundToInt(changes[i].time * 100f), 0, MAX_TIME);
                data[i * STRIDE] = (byte)(time & 0xFF);
                data[i * STRIDE + 1] = (byte)(time >> 8);
                data[i * STRIDE + 2] = (byte)changes[i].shape;
            }
            return new MouthTrack { _data = data };
        }
    }
}
