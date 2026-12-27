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
        /// <summary>Prefix of every state the idle builder writes (UpperBody layer).</summary>
        public const string IDLE_PREFIX = "Idle_";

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
            [Tooltip("The clip closes both hands itself (a tool held with two hands): grip is not asked for.")]
            public bool clipFingers;
            [Tooltip("Thing carried on the body while working (a harvest basket on the thigh): no collider, not an item. None = nothing.")]
            public GameObject wornProp;
            [Tooltip("Bone it hangs on.")]
            public HumanBodyBones wornBone = HumanBodyBones.Hips;
            [Tooltip("Its pose on that bone, fitted on the work clip.")]
            public Vector3 wornPosition;
            public Vector3 wornEuler;
        }

        /// <summary>A short move of a man who stands with nothing to do.</summary>
        [Serializable]
        public class IdleClip
        {
            [Tooltip("UpperBody state (Idle_<clip file name>).")]
            public string stateName;
            [Tooltip("Uses the arms: not played with a torch, a shield or a weapon in hand.")]
            public bool needsHands;
        }

        /// <summary>One of the things on the table in front of an eater: a bowl, a spoon, bread, a mug.</summary>
        [Serializable]
        public class MealItem
        {
            [Tooltip("Shown while eating only (no collider, not an item).")]
            public GameObject prefab;
            [Tooltip("Pose on the right-hand bone while its course is eaten.")]
            public Vector3 heldPosition;
            public Quaternion heldRotation = Quaternion.identity;
            [Tooltip("Lies on the table between courses. Off = hidden until it is held (a spoon).")]
            public bool onTable = true;
            [Tooltip("Pose on the table, from the eater's root: x right, y over the table top, z ahead.")]
            public Vector3 tablePosition;
            public Vector3 tableEuler;
        }

        /// <summary>A course: one looping clip and what it holds.</summary>
        [Serializable]
        public class EatCourse
        {
            [Tooltip("Base state looped while eating (Activity_<clip file name>).")]
            public string stateName;
            [Tooltip("Length of the clip: a course ends after whole loops, hands down.")]
            [Min(0.5f)] public float loopSeconds = 10f;
            [Tooltip("Loops of one course (random in this range).")]
            public Vector2Int loops = new Vector2Int(1, 3);
            [Tooltip("Index into mealItems of the thing in the right hand. -1 = none.")]
            public int heldItem = -1;
            [Tooltip("Index into mealItems of the thing pulled up close for this course (the bowl). -1 = none.")]
            public int nearItem = -1;
            public Vector3 nearPosition;
            [Tooltip("Left out where there is no table in front of the seat.")]
            public bool needsTable;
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

        [Header("Standing idle (Stand blocks)")]
        [Tooltip("Played now and then, never the same twice running. Built by Tools/Characters/Build Idle Clips.")]
        public IdleClip[] idleClips = Array.Empty<IdleClip>();
        [Tooltip("Seconds between two of them (random in this range, each NPC on its own).")]
        public Vector2 idleInterval = new Vector2(25f, 70f);

        [Header("Meals (Eat blocks)")]
        public MealItem[] mealItems = Array.Empty<MealItem>();
        public EatCourse[] eatCourses = Array.Empty<EatCourse>();
        [Tooltip("Seconds an eater just sits before his first bite (random in this range): men who sit down together don't eat in step.")]
        public Vector2 firstBiteDelay = new Vector2(0.4f, 3f);
        [Tooltip("Seconds he just sits between two courses (random in this range).")]
        public Vector2 coursePause = new Vector2(1f, 4f);
        [Tooltip("Height of a table top over the eater's root that the clips are made for.")]
        [Min(0.1f)] public float tableHeight = 0.737f;
        [Tooltip("A top further than this from it isn't a table to eat at.")]
        [Min(0.01f)] public float tableTolerance = 0.12f;
        [Tooltip("Metres per second a dish slides when it is pulled up or put aside.")]
        [Min(0.05f)] public float dishSpeed = 0.5f;
        public LayerMask tableMask = 1;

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
