namespace Game.Dialogue
{
    /// <summary>How a spoken line is said. Sets its loudness and range (<c>NpcVoiceConfigSO</c>). Serialized by value.</summary>
    public enum BarkDelivery
    {
        Plain = 0,
        Shout = 1,
        Threat = 2,
        Whisper = 3,
    }
}
