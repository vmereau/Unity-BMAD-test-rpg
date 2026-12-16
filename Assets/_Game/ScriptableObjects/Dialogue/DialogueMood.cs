namespace Game.Dialogue
{
    /// <summary>
    /// What the speaker's body shows while it says a line (spec-dialogue-talking-gestures). Explicit ints: saved in dialogue
    /// assets. The voice has its own setting (<see cref="BarkDelivery"/>).
    /// </summary>
    public enum DialogueMood
    {
        Neutral = 0,
        Explain = 1,
        Angry = 2,
        Afraid = 3,
        Refuse = 4,
        Sad = 5,
        Warm = 6,
    }

    public static class DialogueMoodRules
    {
        /// <summary>
        /// The mood a line shows. A line nobody gave a mood takes it from how it is said: a shout or a threat is angry.
        /// </summary>
        public static DialogueMood Resolve(DialogueMood mood, BarkDelivery delivery) =>
            mood == DialogueMood.Neutral && (delivery == BarkDelivery.Shout || delivery == BarkDelivery.Threat)
                ? DialogueMood.Angry
                : mood;
    }
}
