using Game.Core;
using Game.Dialogue;
using Game.NPC;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Two fighters who train in the ring during the sign-up hours while no fight is on (spec-arena-sparring), run by
    /// <see cref="ArenaSparring"/>. Referenced by an <see cref="ArenaLadderSO"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/World/Arena Spar", fileName = "ArenaSpar_")]
    public class ArenaSparSO : ScriptableObject
    {
        public NPCEntity firstFighter;
        public NPCEntity secondFighter;

        [Tooltip("What each man answers when he is talked to while they spar, in place of his topics. Empty = his usual topics.")]
        public StartDialogueNode firstTraining;
        public StartDialogueNode secondTraining;

        [Tooltip("Shortest and longest bout (s).")]
        public Vector2 boutSeconds = new Vector2(20f, 30f);
        [Tooltip("Shortest and longest rest between bouts (s). They can be talked to then.")]
        public Vector2 restSeconds = new Vector2(10f, 15f);
        [Tooltip("From the ring's centre to each man's mark (m).")]
        [Min(0.5f)] public float markDistance = 1.5f;
        [Tooltip("A bout ends when either man gets this far from the centre (m): short of the ring's lining.")]
        [Min(1f)] public float maxDrift = 5f;
        [Tooltip("Seconds without the player in the ring before a bout starts (again).")]
        [Min(0f)] public float restartDelay = 12f;
        [Tooltip("They give up when they haven't reached their marks after this long (s).")]
        [Min(5f)] public float gatherSeconds = 90f;
        [Tooltip("OnTimeSkipped: sleeping or waiting ends the spar, so nobody walks out of a skipped hour.")]
        public GameEventSO_Float onTimeSkipped;

        public NPCEntity Fighter(int index) => index == 0 ? firstFighter : secondFighter;
        public StartDialogueNode Training(int index) => index == 0 ? firstTraining : secondTraining;

        /// <summary>Why this spar can't run, or null when it is complete.</summary>
        public string Problem()
        {
            if (firstFighter == null || secondFighter == null) return "is missing a fighter";
            if (firstFighter == secondFighter) return "has the same man twice";
            if (boutSeconds.x <= 0f || boutSeconds.y < boutSeconds.x) return "has no valid bout length";
            if (restSeconds.x <= 0f || restSeconds.y < restSeconds.x) return "has no valid rest length";
            if (maxDrift <= markDistance) return "ends a bout before it starts (max drift within the marks)";
            return null;
        }
    }
}
