namespace Game.World
{
    /// <summary>How an arena fight ended (or not yet).</summary>
    public enum ArenaEnding
    {
        Ongoing,
        /// <summary>The fighter was knocked out: the won fact is set, the purse is owed.</summary>
        Win,
        /// <summary>The player was knocked out by the fighter: the fee is lost, the fighter robs him as usual.</summary>
        Loss,
        /// <summary>The player drew a weapon or left the ring: the fight stops at once, the fee is lost.</summary>
        Forfeit,
        /// <summary>The fight broke off another way (the fighter dead or disengaged): the fee is lost.</summary>
        BrokenOff
    }

    /// <summary>Where <see cref="ArenaMatch"/> stands: no fight, paid and waiting, challenge accepted, fighting.</summary>
    public enum ArenaPhase { Idle, SignedUp, Challenged, Fighting }

    /// <summary>Where <see cref="ArenaSparring"/> stands: nothing on, walking to the marks, fighting, resting on them.</summary>
    public enum SparPhase { Off, Gathering, Bout, Rest }

    /// <summary>What the spar does next.</summary>
    public enum SparStep { Stay, StartBout, EndBout, Release }

    /// <summary>What <see cref="ArenaRules.NextSparStep"/> decides on, read each frame.</summary>
    public struct SparSituation
    {
        /// <summary>Sign-up hours, no arena fight, no crowd, no load.</summary>
        public bool Open;
        /// <summary>Both routines are still held by the spar.</summary>
        public bool MenHeld;
        /// <summary>A man is dead, down or in another fight.</summary>
        public bool Broken;
        /// <summary>Both could start now: not talking, not about to, not recovering.</summary>
        public bool MenFree;
        public bool MenAtMarks;
        /// <summary>Both are fighting each other.</summary>
        public bool Fighting;
        public bool Drifted;
        public bool PlayerInRing;
        /// <summary>The player is in the ring or left it only a moment ago.</summary>
        public bool PlayerAround;
        /// <summary>The bout, the rest or the walk in has lasted its time.</summary>
        public bool TimeUp;
    }

    /// <summary>Pure rules of <see cref="ArenaMatch"/> (spec-arena-fights-4-one-fight). Tested by <c>ArenaRulesTests</c>.</summary>
    public static class ArenaRules
    {
        /// <summary>Index of the first fight not won yet, or -1 when every fight is won (or there is none).</summary>
        public static int NextFight(bool[] won) => NextFight(won, null);

        /// <summary>
        /// Save in combat (spec-save-in-combat): a saved match resumes only when its rung (<paramref name="savedFightIndex"/>,
        /// -1 = not in the ladder) is still the next fight under the loaded facts.
        /// </summary>
        public static bool CanResume(int savedFightIndex, int nextFightIndex) =>
            savedFightIndex >= 0 && savedFightIndex == nextFightIndex;

        /// <summary>The saved phase name as a phase past the sign-up; false for Idle, empty or unknown names.</summary>
        public static bool TryReadSavedPhase(string name, out ArenaPhase phase)
        {
            phase = ArenaPhase.Idle;
            // Exact names only: Enum.TryParse would also take numbers and "A, B" lists.
            switch (name)
            {
                case nameof(ArenaPhase.SignedUp):   phase = ArenaPhase.SignedUp; return true;
                case nameof(ArenaPhase.Challenged): phase = ArenaPhase.Challenged; return true;
                case nameof(ArenaPhase.Fighting):   phase = ArenaPhase.Fighting; return true;
                default: return false;
            }
        }

        /// <summary>
        /// Index of the first fight neither won nor with a dead fighter (spec-arena-fights-6-full-ladder), or -1 when none
        /// is left: the ladder is climbed, or its last men are dead (a dead champion ends the chain). <paramref name="dead"/>
        /// may be null or shorter (missing = alive).
        /// </summary>
        public static int NextFight(bool[] won, bool[] dead)
        {
            if (won == null) return -1;
            for (int i = 0; i < won.Length; i++)
                if (!IsDone(i, won, dead)) return i;
            return -1;
        }

        /// <summary>
        /// The rung at <paramref name="index"/> is reached once every rung before it is won or its fighter dead. Stays true
        /// after the rung itself is done. Out of range = false.
        /// </summary>
        public static bool IsReached(int index, bool[] won, bool[] dead) => IsReached(index, won, dead, null);

        /// <summary>
        /// As <see cref="IsReached(int,bool[],bool[])"/>, but a won rung also needs its purse claimed
        /// (spec-arena-silas-dialogue-pass): the organiser offers the next fight only once the last one is paid. A rung
        /// whose man died unbeaten has no purse and is done. <paramref name="paid"/> may be null or shorter (missing = paid).
        /// </summary>
        public static bool IsReached(int index, bool[] won, bool[] dead, bool[] paid)
        {
            if (won == null || index < 0 || index >= won.Length) return false;
            for (int i = 0; i < index; i++)
                if (!IsClosedOut(i, won, dead, paid)) return false;
            return true;
        }

        // Won → the purse claimed; not won → its man dead.
        private static bool IsClosedOut(int i, bool[] won, bool[] dead, bool[] paid) =>
            won[i] ? paid == null || i >= paid.Length || paid[i] : dead != null && i < dead.Length && dead[i];

        private static bool IsDone(int i, bool[] won, bool[] dead) =>
            won[i] || (dead != null && i < dead.Length && dead[i]);

        /// <summary>
        /// A running fight. A dead fighter breaks it off (the knockout comes first, so a stomp lands after the win); then the
        /// fighter down is a win, the player down (in this fight) a loss, a forfeit, and the fighter no longer fighting the
        /// player breaks it off.
        /// </summary>
        public static ArenaEnding Evaluate(bool fighterDead, bool fighterUnconscious, bool playerKnockedOutByFighter,
            bool forfeit, bool fighterFightingPlayer)
        {
            if (fighterDead) return ArenaEnding.BrokenOff;
            if (fighterUnconscious) return ArenaEnding.Win;
            if (playerKnockedOutByFighter) return ArenaEnding.Loss;
            if (forfeit) return ArenaEnding.Forfeit;
            return fighterFightingPlayer ? ArenaEnding.Ongoing : ArenaEnding.BrokenOff;
        }

        /// <summary>
        /// A forfeit: the player stands outside the ring, has a weapon drawn (fists drawn are the fight; a sheathed weapon
        /// isn't), or put on armor, a helmet or an offhand item (shield, torch) after the challenge, which checked he was bare-handed.
        /// </summary>
        public static bool IsForfeit(bool outOfRing, bool drawn, bool weaponEquipped, bool armorOrOffhandOn) =>
            outOfRing || (drawn && weaponEquipped) || armorOrOffhandOn;

        /// <summary>
        /// Outside the ring: farther than <paramref name="radius"/> from the centre on the ground plane, or standing higher
        /// than <paramref name="maxHeight"/> above it (on the lining or climbing out). The height counts only while
        /// <paramref name="grounded"/>: a jump inside the ring goes higher than the lining. The limit is a rule, never a collider.
        /// </summary>
        public static bool IsOutOfRing(float flatDistance, float heightAboveCentre, bool grounded, float radius, float maxHeight) =>
            flatDistance > radius || (grounded && heightAboveCentre > maxHeight);

        /// <summary>
        /// The spar between two fighters (spec-arena-sparring). It is given up when the hours end, a fight takes the ring, a
        /// man is lost to it or they can't reach their marks; the player in the ring only ends the bout, and the next one waits
        /// until he has been out a while and both men are free (he may be talking to one).
        /// </summary>
        public static SparStep NextSparStep(SparPhase phase, in SparSituation s)
        {
            if (phase == SparPhase.Off) return SparStep.Stay;
            if (!s.Open || !s.MenHeld || s.Broken) return SparStep.Release;
            if (phase == SparPhase.Bout)
                return s.PlayerInRing || s.TimeUp || s.Drifted || !s.Fighting ? SparStep.EndBout : SparStep.Stay;
            bool ready = s.MenFree && s.MenAtMarks && !s.PlayerAround;
            if (phase == SparPhase.Rest) return ready && s.TimeUp ? SparStep.StartBout : SparStep.Stay;
            if (ready) return SparStep.StartBout;
            return s.TimeUp && s.MenFree && !s.MenAtMarks ? SparStep.Release : SparStep.Stay;
        }

        /// <summary>
        /// The accepted challenge turns into the fight once the dialogue is closed and both men stand in the ring: a challenge
        /// made outside starts when the player walks in (never an instant forfeit), and one made while the fighter is still
        /// walking to the ring starts when he gets there (started from his evening spot he lost sight of the player and gave up).
        /// </summary>
        public static bool CanStart(bool dialogueClosed, bool playerInRing, bool fighterInRing) =>
            dialogueClosed && playerInRing && fighterInRing;
    }
}
