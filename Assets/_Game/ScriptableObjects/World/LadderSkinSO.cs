using UnityEngine;

namespace Game.World
{
    public enum LadderBarShape { Round, Flat }

    /// <summary>
    /// What a ladder looks like (spec-generic-ladders-skins): the shape, size and material of its stringers and rungs. Look
    /// only: where the rungs are comes from <see cref="LadderRules.RungHeight"/>, and every skin puts their top at the same
    /// height, so hands and feet land on any of them. Meshes are made from it by <c>LadderVisualBuilder</c> (editor).
    /// Assets: <c>Data/World/Ladders/</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/World/Ladder Skin", fileName = "LadderSkin_")]
    public class LadderSkinSO : ScriptableObject
    {
        /// <summary>One kind of bar: a stringer or a rung.</summary>
        [System.Serializable]
        public struct Bar
        {
            public LadderBarShape shape;
            [Tooltip("Metres. Stringer: across the ladder. Rung: its height. A round bar's diameter.")]
            [Min(0.01f)] public float thickness;
            [Tooltip("Metres, front to back. Flat bars only.")]
            [Min(0.01f)] public float depth;
            public Material material;
            [Tooltip("Metres of bar per texture tile along U. 0 = the whole bar inside the UV patch (texture atlases).")]
            [Min(0f)] public float metresPerTile;
            [Tooltip("Part of the texture used: V band of a tiled bar (y, height); the whole patch otherwise.")]
            public Rect uvPatch;

            public float Depth => shape == LadderBarShape.Round ? thickness : depth;
        }

        [Tooltip("From the middle of the ladder to the middle of a stringer (m). The climb clips hold the stringers at 0.3.")]
        [Range(0.28f, 0.32f)] [SerializeField] private float _halfWidth = 0.3f;
        [Tooltip("Stringers above the deck (m), to hold on to while stepping off: the climb clips hold them up to 1 m.")]
        [Range(1.02f, 1.5f)] [SerializeField] private float _aboveDeck = 1.05f;
        [Tooltip("Rung ends past the middle of the stringers (m).")]
        [Range(0f, 0.2f)] [SerializeField] private float _rungOverhang = 0.06f;
        [Tooltip("How crooked it is (m): stringers wander and rung ends vary by this much. Never the rungs' height.")]
        [Range(0f, 0.02f)] [SerializeField] private float _irregularity = 0.005f;
        [SerializeField] private Bar _stringer = new Bar { thickness = 0.08f, depth = 0.05f, metresPerTile = 2f, uvPatch = new Rect(0f, 0.3f, 1f, 0.2f) };
        [SerializeField] private Bar _rung = new Bar { thickness = 0.04f, depth = 0.04f, metresPerTile = 2f, uvPatch = new Rect(0f, 0.3f, 1f, 0.2f) };

        public float HalfWidth => _halfWidth;
        public float AboveDeck => _aboveDeck;
        public float RungOverhang => _rungOverhang;
        public float Irregularity => _irregularity;
        public Bar Stringer => _stringer;
        public Bar Rung => _rung;
    }
}
