using Game.Core;
using Game.Dialogue;
using Game.NPC;
using System;
using UnityEngine;

namespace Game.World
{
    /// <summary>Two men who train together.</summary>
    [Serializable]
    public class SparPair
    {
        public NPCEntity firstFighter;
        public NPCEntity secondFighter;

        [Tooltip("What each man answers when he is talked to while they spar, in place of his topics. Empty = his usual topics.")]
        public StartDialogueNode firstTraining;
        public StartDialogueNode secondTraining;

        public NPCEntity Fighter(int index) => index == 0 ? firstFighter : secondFighter;
        public StartDialogueNode Training(int index) => index == 0 ? firstTraining : secondTraining;
    }

    /// <summary>
    /// The pairs who train in the ring, turn by turn, during the sign-up hours while no fight is on (spec-arena-sparring), run by
    /// <see cref="ArenaSparring"/>. Referenced by an <see cref="ArenaLadderSO"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/World/Arena Spar", fileName = "ArenaSpar_")]
    public class ArenaSparSO : ScriptableObject
    {
        [Tooltip("In turn, from the first one. A pair that can't come (a man dead, asleep, busy) misses its turn.")]
        public SparPair[] pairs = Array.Empty<SparPair>();
        [Tooltip("Bouts a pair fights before the next one takes the ring.")]
        [Min(1)] public int boutsPerTurn = 3;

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

        /// <summary>Why this spar can't run, or null when it is complete.</summary>
        public string Problem()
        {
            if (pairs == null || pairs.Length == 0) return "has no pair";
            foreach (SparPair pair in pairs)
            {
                if (pair == null || pair.firstFighter == null || pair.secondFighter == null) return "is missing a fighter";
                if (pair.firstFighter == pair.secondFighter) return "has the same man twice";
                if (pair.firstFighter.DetectionRange <= 0f || pair.secondFighter.DetectionRange <= 0f)
                    return $"has a passive man ({pair.firstFighter.name} / {pair.secondFighter.name}: DetectionRange 0): he never fights";
            }
            if (boutSeconds.x <= 0f || boutSeconds.y < boutSeconds.x) return "has no valid bout length";
            if (restSeconds.x <= 0f || restSeconds.y < restSeconds.x) return "has no valid rest length";
            if (maxDrift <= markDistance) return "ends a bout before it starts (max drift within the marks)";
            return null;
        }
    }
}
