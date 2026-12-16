using UnityEngine;

namespace Game.Dialogue
{
    /// <summary>
    /// One line an NPC says, with the identity its voice clips are tied to: the asset that holds it plus a number inside
    /// that asset (a <see cref="BarkSetSO"/> line id; 0 for a <see cref="DialogueNode"/>). Never its list position.
    /// </summary>
    public readonly struct SpokenLine
    {
        /// <summary>Asset holding the line. Null = plain text without a voice (fallback lines, unvoiced topics).</summary>
        public readonly ScriptableObject Source;
        public readonly int Id;
        public readonly string Text;
        public readonly BarkDelivery Delivery;
        /// <summary>What the speaker's body shows (dialogue only; barks have none). Never changes the voice.</summary>
        public readonly DialogueMood Mood;

        public SpokenLine(ScriptableObject source, int id, string text, BarkDelivery delivery,
            DialogueMood mood = DialogueMood.Neutral)
        {
            Source = source;
            Id = id;
            Text = text;
            Delivery = delivery;
            Mood = mood;
        }

        public bool HasText => !string.IsNullOrEmpty(Text);
        public bool IsVoiced => Source != null;

        /// <summary>Text shown without looking for a clip.</summary>
        public static SpokenLine Unvoiced(string text) => new(null, 0, text, BarkDelivery.Plain);
    }
}
