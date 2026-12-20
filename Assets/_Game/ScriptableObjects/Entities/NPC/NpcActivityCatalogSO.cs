using System;
using Game.AI;
using Game.Animations;
using UnityEngine;

namespace Game.NPC
{
    /// <summary>
    /// What the routine activities look like (spec-npc-activities-seats): per <see cref="NpcWorkKind"/> the Base
    /// <c>Activity_</c> state that loops and the tool held in the right hand, and the silent NPC-to-NPC talk (which talking
    /// gestures the speaker and the listeners play, how long a turn lasts). States come from
    /// <c>Tools/Characters/Build Activity Clips</c>; wiring a new clip is a rename of its file or of the state name here.
    /// Sitting clips are named by each <c>Seat</c> (a stool and a log need different heights).
    /// </summary>
    [CreateAssetMenu(menuName = "Game/NPC/Activity Catalog", fileName = "NpcActivityCatalog")]
    public class NpcActivityCatalogSO : ScriptableObject
    {
        /// <summary>Prefix of every state the activity builder writes (Base layer).</summary>
        public const string STATE_PREFIX = "Activity_";

        [Serializable]
        public class WorkEntry
        {
            public NpcWorkKind kind;
            [Tooltip("Base state looped while working (Activity_<clip file name>).")]
            public string stateName;
            [Tooltip("Placeholder tool parented to the right-hand socket (no collider, not an item). None = bare hands.")]
            public GameObject heldProp;
            [Tooltip("Tool pose in the right-hand socket.")]
            public Vector3 propPosition;
            public Vector3 propEuler;
            [Tooltip("Right-hand finger pose while working (OneHandGrip for a tool, Relaxed for picking).")]
            public HandPose grip = HandPose.OneHandGrip;
        }

        [Tooltip("One entry per work kind. A kind without an entry makes the NPC stand (one warning).")]
        public WorkEntry[] work = Array.Empty<WorkEntry>();

        [Tooltip("Seconds of cross-fade into and out of an activity state.")]
        [Min(0.05f)] public float activityBlend = 0.4f;
        [Tooltip("Degrees off the spot's facing below which the NPC counts as settled and starts its activity.")]
        [Min(1f)] public float settleAngle = 15f;

        [Header("Silent talk (Talk blocks)")]
        [Tooltip("Talk spots closer than this (flat metres) form one group.")]
        [Min(0.5f)] public float talkGroupRadius = 4f;
        [Tooltip("Seconds one member keeps the word before the next one speaks.")]
        [Min(1f)] public float talkTurnSeconds = 7f;
        [Tooltip("Seconds between two gestures of the speaker (random in this range).")]
        public Vector2 speakerGestureInterval = new Vector2(1.5f, 3.5f);
        [Tooltip("Seconds between two listener reactions (random in this range); each one plays with listenChance.")]
        public Vector2 listenerGestureInterval = new Vector2(3f, 7f);
        [Range(0f, 1f)] public float listenChance = 0.5f;
        [Tooltip("UpperBody states the speaker picks from (Gesture_<clip>, the talking gestures).")]
        public string[] speakerGestures = Array.Empty<string>();
        [Tooltip("UpperBody states a listener may play (a nod, an acknowledgement).")]
        public string[] listenerGestures = Array.Empty<string>();
        [Tooltip("Seconds of cross-fade of a talk gesture.")]
        [Min(0.05f)] public float gestureBlend = 0.3f;
        [Tooltip("Hook: Base state for two seated NPCs side by side talking (empty = they just sit). Not played yet.")]
        public string sitTalkState = "";

        /// <summary>The entry of <paramref name="kind"/> with a state name; false when missing.</summary>
        public bool TryGetWork(NpcWorkKind kind, out WorkEntry entry)
        {
            if (work != null)
                foreach (WorkEntry w in work)
                    if (w != null && w.kind == kind && !string.IsNullOrEmpty(w.stateName))
                    {
                        entry = w;
                        return true;
                    }
            entry = null;
            return false;
        }
    }
}
