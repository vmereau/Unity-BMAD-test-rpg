using Game.Core;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// The arena's ladder, in order (spec-arena-fights-6-full-ladder): read by the scene's <see cref="ArenaMatch"/> and by
    /// <see cref="ArenaRungReachedFact"/>, so the organiser's topics and the match agree on who is next. A fight is done
    /// when its won fact or its fighter's killed fact is true; the next fight is the first not done. The organiser's
    /// reached fact also waits for a won fight's purse (spec-arena-silas-dialogue-pass), so the match may already point
    /// at a rung whose sign-up is still hidden. Nothing about a
    /// fighter lives in code: a new rung is an <see cref="ArenaFightSO"/> added here.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/World/Arena Ladder", fileName = "ArenaLadder_")]
    public class ArenaLadderSO : ScriptableObject
    {
        [Tooltip("The fights, first rung first. The champion is the last.")]
        public ArenaFightSO[] fights = System.Array.Empty<ArenaFightSO>();

        [Tooltip("Optional: two men who spar in the ring while no fight is on (spec-arena-sparring). None = the ring stays empty.")]
        public ArenaSparSO spar;

        /// <summary>Index of <paramref name="fight"/> in the ladder, or -1.</summary>
        public int IndexOf(ArenaFightSO fight) => fight == null ? -1 : System.Array.IndexOf(fights, fight);

        /// <summary>Why this ladder can't run, or null when every rung is complete and listed once.</summary>
        public string Problem()
        {
            if (fights == null || fights.Length == 0) return "has no fights";
            for (int i = 0; i < fights.Length; i++)
            {
                if (fights[i] == null) return $"slot {i} is empty";
                string problem = fights[i].Problem();
                if (problem != null) return $"fight '{fights[i].name}' {problem}";
                for (int j = 0; j < i; j++)
                {
                    ArenaFightSO a = fights[j], b = fights[i];
                    if (a == b) return $"lists '{b.name}' twice";
                    // Two rungs sharing a man, a signal or a fact can't be told apart: one win would close both.
                    if (a.fighter == b.fighter || a.signUpSignal == b.signUpSignal || a.challengeSignal == b.challengeSignal
                        || a.wonFact == b.wonFact || a.signedUpFact == b.signedUpFact)
                        return $"fights '{a.name}' and '{b.name}' share a fighter, a signal or a fact";
                }
            }
            return null;
        }

        /// <summary>Reads each rung's won and dead state now. False / false without a <see cref="WorldStateManager"/>.</summary>
        public void ReadState(WorldStateManager wsm, out bool[] won, out bool[] dead)
        {
            int n = fights?.Length ?? 0;
            won = new bool[n];
            dead = new bool[n];
            if (wsm == null) return;
            for (int i = 0; i < n; i++)
            {
                ArenaFightSO fight = fights[i];
                if (fight == null) continue;
                won[i] = fight.wonFact != null && wsm.GetFact(fight.wonFact);
                dead[i] = fight.DeadFact != null && wsm.GetFact(fight.DeadFact);
            }
        }

        /// <summary>As <see cref="ReadState(WorldStateManager,out bool[],out bool[])"/>, plus each rung's purse claimed
        /// (its <see cref="ArenaFightSO.purseFact"/> played; no purse fact = true).</summary>
        public void ReadState(WorldStateManager wsm, out bool[] won, out bool[] dead, out bool[] paid)
        {
            ReadState(wsm, out won, out dead);
            int n = won.Length;
            paid = new bool[n];
            for (int i = 0; i < n; i++)
            {
                DialogueFact purse = fights[i] != null ? fights[i].purseFact : null;
                paid[i] = purse == null || (wsm != null && wsm.IsDialoguePlayed(purse));
            }
        }
    }
}
