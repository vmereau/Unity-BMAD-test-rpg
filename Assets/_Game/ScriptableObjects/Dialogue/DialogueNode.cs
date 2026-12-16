using UnityEngine;

namespace Game.Dialogue
{
    public abstract class DialogueNode : ScriptableObject
    {
        [Header("Content")]
        [Tooltip("Text for this node. StartDialogueNode: topic label. TextDialogueNode: NPC speech. ChoiceDialogueNode: NPC text above choices.")]
        public string text;

        [Header("Navigation")]
        [Tooltip("Next node in the chain. Null = end of dialogue. Not used by ChoiceDialogueNode.")]
        public DialogueNode nextNode;

        [Header("Voice (spec-npc-voice-system)")]
        [Tooltip("The NPC says this line in its own voice. For lines shared by many NPCs, and the topics of an NPC with its own voice " +
                 "(Tools/Audio/NPC Voices then asks for them).")]
        [SerializeField] private bool _voiced;
        [Tooltip("How the line is said: the voice only. Shout / Threat also make a Neutral line's gesture an Angry one.")]
        [SerializeField] private BarkDelivery _delivery;

        [Header("Body (spec-dialogue-talking-gestures)")]
        [Tooltip("What the speaking NPC's body shows while it says the line. Neutral needs no thought: leave it for ordinary lines.")]
        [SerializeField] private DialogueMood _mood;

        /// <summary>This node's line, tied to its voice clips when it is voiced (an unvoiced one keeps its delivery for the gesture).</summary>
        public SpokenLine Spoken => new(_voiced ? this : null, 0, text, _delivery, _mood);

        [Tooltip("Stable id (the asset GUID, synced in the editor). Keys the persisted 'seen' state of this node and its choices.")]
        [SerializeField] private string _id;

        /// <summary>Stable runtime id — empty until the asset has been validated in the editor.</summary>
        public string Id => _id;

        public virtual bool IsEndNode() => nextNode == null;

#if UNITY_EDITOR
        protected virtual void OnValidate()
        {
            // Synced to the asset GUID so a duplicated asset (Ctrl+D) gets its own id.
            string path = UnityEditor.AssetDatabase.GetAssetPath(this);
            if (string.IsNullOrEmpty(path)) return;
            string guid = UnityEditor.AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid) || guid == _id) return;
            _id = guid;
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}
