namespace Game.Animations
{
    /// <summary>What the speaking NPC does with its gesture this frame.</summary>
    public enum GestureStep
    {
        /// <summary>Nothing to do.</summary>
        Idle,
        /// <summary>A line is waiting for its gesture: the body is busy, or the running gesture is about to end.</summary>
        Wait,
        /// <summary>A line is waiting for the NPC to face the player, and for nothing else: this wait is limited.</summary>
        WaitForTurn,
        /// <summary>The line is served as it is: the running gesture goes on, or the mood has none.</summary>
        Keep,
        /// <summary>Play a gesture for the line (over the running one, if any).</summary>
        Start,
        /// <summary>Let go of the running gesture.</summary>
        Release,
    }

    /// <summary>Pure decision of the dialogue gestures (<c>DialogueGestureTests</c>), evaluated every frame.</summary>
    public static class DialogueGestureRules
    {
        /// <param name="hasLine">This NPC's line is on screen.</param>
        /// <param name="interrupted">The body belongs to something else: full-body state, weapon action, combat.</param>
        /// <param name="newLine">The line on screen has not been served yet.</param>
        /// <param name="playing">A gesture is playing (not one already blending out).</param>
        /// <param name="sameMood">The running gesture shows the line's mood.</param>
        /// <param name="nearlyOver">The running gesture has too little left to serve a new line.</param>
        /// <param name="hasGesture">The set has a gesture for the line's mood.</param>
        /// <param name="settled">The Base layer is not blending between states (getting up, waking).</param>
        /// <param name="facing">The NPC roughly faces the player.</param>
        /// <param name="turnWaited">Seconds this line already spent on <see cref="GestureStep.WaitForTurn"/>.</param>
        public static GestureStep Next(bool hasLine, bool interrupted, bool newLine, bool playing, bool sameMood,
            bool nearlyOver, bool hasGesture, bool settled, bool facing, float turnWaited, float maxTurnWait)
        {
            if (!hasLine) return playing ? GestureStep.Release : GestureStep.Idle;
            if (interrupted) return playing ? GestureStep.Release : newLine ? GestureStep.Wait : GestureStep.Idle;
            if (!newLine) return GestureStep.Idle;
            // Lines skipped quickly: nothing restarts. One that comes as the gesture ends gets its own right after it.
            if (playing && sameMood) return nearlyOver ? GestureStep.Wait : GestureStep.Keep;
            if (!hasGesture) return playing ? GestureStep.Release : GestureStep.Keep;
            if (!settled) return GestureStep.Wait;
            if (!playing && !facing && turnWaited < maxTurnWait) return GestureStep.WaitForTurn;
            return GestureStep.Start;
        }
    }
}
