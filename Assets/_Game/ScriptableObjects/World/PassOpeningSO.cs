using System;
using Game.Core;
using Game.Dialogue;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Data of the opening on the mountain pass (spec-area-1-design-mountain-pass): its facts, forced topics, lines and tunables. The
    /// cast, the road and the spots stay on <c>PassOpening</c> in the scene.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/World/Pass Opening", fileName = "PassOpening_")]
    public class PassOpeningSO : ScriptableObject
    {
        /// <summary>What is said at one place of the morning's road.</summary>
        [Serializable]
        public class Beat
        {
            [Tooltip("Lane point at which it is said.")]
            public int point;
            [Tooltip("Who: 0 = the leader, 1 and on = the others in marching order.")]
            public int speaker;
            public BarkSetSO barks;
            [Tooltip("Seconds the convoy stands still for it. 0 = said on the walk.")]
            [Min(0f)] public float hold;
        }

        [Header("State: kept for later parts")]
        [Tooltip("The opening is over: the arrival at the camp may start, and the quest about the player's belongings.")]
        public WorldFact doneFact;
        [Tooltip("The player was there when the worker fell.")]
        public WorldFact sawFallFact;

        [Header("State: this evening and morning only (cleared at the end)")]
        public WorldFact begunFact;
        public WorldFact sergeantMetFact;
        [Tooltip("The worker may come over with his offer (NpcApproachTalk's condition).")]
        public WorldFact offerReadyFact;
        public WorldFact fallenFact;
        public WorldFact foughtFact;
        public WorldFact wonFact;
        public WorldFact morningFact;
        public WorldFact rollCallDoneFact;
        [Tooltip("Set at the start when this machine has played the opening before: shows the sergeant's skip answer.")]
        public WorldFact knownFact;
        [Tooltip("Read: the player had his stew.")]
        public DialogueFact ateFact;
        [Tooltip("Read: the player goes to the ruins with the worker.")]
        public DialogueFact comeFact;
        [Tooltip("Read: the player asked to be woken at the camp's gate.")]
        public DialogueFact skipFact;
        [Tooltip("Facts of the evening's talks, cleared at the end with the rest.")]
        public Fact[] eveningTalkFacts = Array.Empty<Fact>();

        [Header("Forced topics")]
        public StartDialogueNode welcome;
        public StartDialogueNode rollCall;

        [Header("Lines")]
        public BarkSetSO comeInBarks;
        public BarkSetSO followMeBarks;
        [Tooltip("The worker, on the last whole rock.")]
        public BarkSetSO beforeJumpBarks;
        public BarkSetSO fallBarks;
        public BarkSetSO rollCallBarks;
        public BarkSetSO keepUpBarks;
        public BarkSetSO farewellBarks;
        public Beat[] beats = Array.Empty<Beat>();
        [Min(0.5f)] public float bubbleDuration = 4.5f;

        [Header("Hours")]
        [Range(0, 23)] public int eveningHour = 19;
        [Range(0, 59)] public int eveningMinute = 20;
        [Range(0, 23)] public int wakeHour = 5;
        [Tooltip("The roll call never stands before this hour: at five or six the road down lies in the dark.")]
        [Range(0, 23)] public int rollCallHour = 7;
        [Range(0, 23)] public int gateHour = 8;

        [Header("Evening")]
        [Min(1f)] public float welcomeDistance = 5f;
        [Tooltip("The passage's gate is shut behind the player once he is this far from it.")]
        [Min(1f)] public float gateShutDistance = 14f;
        [Min(0f)] public float offerPatience = 150f;

        [Header("The broken ledge")]
        [Tooltip("The worker goes on while the player is within this distance.")]
        [Min(1f)] public float followDistance = 9f;
        [Min(0.2f)] public float jumpSeconds = 0.75f;
        [Min(0f)] public float jumpHeight = 1.1f;
        [Tooltip("Seconds between his last line and the jump.")]
        [Min(0f)] public float jumpPause = 3.5f;
        [Tooltip("Seconds he stands on the loose rock before it gives way.")]
        [Min(0f)] public float slabHolds = 0.7f;

        [Header("Morning")]
        [Min(1f)] public float rollCallDistance = 7f;
        [Min(1f)] public float marchFollowDistance = 18f;
        [Tooltip("The leader counts as at his point within this distance: wide, so the convoy does not stop at each one.")]
        [Min(0.5f)] public float marchArriveDistance = 4f;
        [Min(1f)] public float keepUpCooldown = 14f;
        [Tooltip("The opening ends when the player is this close to the camp's gate.")]
        [Min(1f)] public float gateDistance = 9f;
        [Tooltip("The convoy's people leave the world once the player is this far.")]
        [Min(5f)] public float leaveDistance = 45f;
    }
}
