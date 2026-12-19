using System;
using Game.Dialogue;
using Game.NPC;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// A moment of a fight a crowd reacts to (spec-arena-fights-7-crowd, spec-camp-brawl-response). "Fighter" = the
    /// player's opponent (the arena's man, or anyone brawling the player). Values are serialized: append only.
    /// </summary>
    public enum CrowdEvent
    {
        Start,       // the fight starts (a brawl crowd: the first spectator reaches his spot)
        PlayerHit,   // the player lands a punch on a fighter
        FighterHit,  // a fighter lands a punch on the player
        Kick,        // either side kicks the other (landed or through a guard)
        Parry,       // either side perfect-blocks the other
        Win,         // a fighter is knocked out
        Loss,        // the player is knocked out
        Forfeit,     // arena only: the player leaves the ring, draws a weapon or puts gear on
    }

    /// <summary>
    /// Who watches a fight and how they react (spec-arena-fights-7-crowd; generalized by spec-camp-brawl-response). Read by
    /// <see cref="ArenaCrowd"/> (a fixed <see cref="spectators"/> list whose scene spots follow it in order) and by
    /// <see cref="BrawlCrowd"/> (no list: spectators picked around any player brawl, the "Brawl crowd" settings). Clips
    /// are UpperBody states <c>Crowd_&lt;clip&gt;</c> built by <c>Tools/Characters/Build Crowd Clips</c> from
    /// <c>Art/Characters/Humanoids/Animations/Crowd/</c>. Nothing about a spectator lives in code.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/World/Crowd", fileName = "Crowd_")]
    public class CrowdSO : ScriptableObject
    {
        /// <summary>Animator state of a crowd clip: this prefix + its clip's name (UpperBody layer).</summary>
        public const string STATE_PREFIX = "Crowd_";

        [Serializable]
        public class Reaction
        {
            public CrowdEvent trigger;
            [Tooltip("Lines said on this event. Empty = no line.")]
            public BarkSetSO barks;
            [Tooltip("Chance that anyone says a line (after the cooldown).")]
            [Range(0f, 1f)] public float barkChance = 1f;
            [Tooltip("How many spectators say a line at once (NpcVoicePlayer lets 3 speak at most).")]
            [Min(1)] public int speakers = 1;
            [Tooltip("Lines on this event ignore the bark cooldown (start and endings).")]
            public bool ignoresCooldown;
            [Tooltip("Speech priority: a higher one replaces a line still waiting in the group.")]
            public int priority;
            [Tooltip("Clips one of which each spectator may play.")]
            public AnimationClip[] clips = Array.Empty<AnimationClip>();
            [Tooltip("Chance for each spectator at his spot to play a clip.")]
            [Range(0f, 1f)] public float clipChance = 1f;
        }

        [Tooltip("Fixed crowd (the arena): who watches, in the order of the scene's spots; the fight's own fighter is " +
                 "skipped. Empty for a brawl crowd, which picks its spectators around the fight.")]
        public NPCEntity[] spectators = Array.Empty<NPCEntity>();

        [Tooltip("One entry per event at most. An event without one passes silently.")]
        public Reaction[] reactions = Array.Empty<Reaction>();

        [Header("Watching")]
        [Tooltip("Clips played now and then by each spectator at his spot while the fight runs.")]
        public AnimationClip[] watchClips = Array.Empty<AnimationClip>();
        [Tooltip("Seconds between two watch clips of one spectator (random in this range).")]
        public Vector2 watchInterval = new(5f, 10f);

        [Header("Timing")]
        [Tooltip("Seconds after a line before an event without ignoresCooldown may raise another.")]
        [Min(0f)] public float barkCooldown = 4f;
        [Tooltip("Seconds a line stays up. 0 = the speech default.")]
        [Min(0f)] public float barkDuration;
        [Tooltip("Spectators react up to this many seconds after the event, so they don't move as one.")]
        [Min(0f)] public float maxReactionDelay = 0.5f;
        [Tooltip("Seconds a clip takes to blend in and out over the idle.")]
        [Min(0.01f)] public float clipBlendTime = 0.3f;
        [Tooltip("Seconds the crowd stays after the ending before going back to its routines.")]
        [Min(0f)] public float lingerSeconds = 8f;
        [Tooltip("Flat distance (m) under which a spectator stands at his spot and may react.")]
        [Min(0.1f)] public float arrivalRadius = 1.2f;

        [Header("Brawl crowd (spectators picked around the fight)")]
        [Tooltip("Free NPCs within this distance (m) of the player gather to watch his brawl.")]
        [Min(1f)] public float pickRadius = 15f;
        [Tooltip("Most spectators at once.")]
        [Min(1)] public int maxSpectators = 6;
        [Tooltip("Distance (m) of the spectators' spots from the ring's centre.")]
        [Min(1f)] public float ringRadius = 4.5f;
        [Tooltip("The ring follows the player once he is this far (m) from its centre.")]
        [Min(0.5f)] public float respotDistance = 2f;

        /// <summary>The reaction to <paramref name="trigger"/>, or null.</summary>
        public Reaction Find(CrowdEvent trigger) =>
            reactions != null ? Array.Find(reactions, r => r != null && r.trigger == trigger) : null;

        public static int StateHash(AnimationClip clip) =>
            clip != null ? Animator.StringToHash(STATE_PREFIX + clip.name) : 0;

        /// <summary>
        /// Why this crowd can't run, or null when it is complete. <paramref name="needsSpectators"/>: a fixed crowd (the
        /// arena) must list at least one spectator.
        /// </summary>
        public string Problem(bool needsSpectators)
        {
            if (needsSpectators && (spectators == null || spectators.Length == 0)) return "has no spectator";
            if (spectators != null)
                for (int i = 0; i < spectators.Length; i++)
                {
                    if (spectators[i] == null) return $"has an empty spectator slot ({i})";
                    if (Array.IndexOf(spectators, spectators[i]) != i) return $"lists {spectators[i].name} twice";
                }
            if (reactions != null)
                foreach (CrowdEvent e in (CrowdEvent[])Enum.GetValues(typeof(CrowdEvent)))
                    if (Array.FindAll(reactions, r => r != null && r.trigger == e).Length > 1) return $"has two reactions to {e}";
            if (watchInterval.x <= 0f || watchInterval.y < watchInterval.x) return "has a watch interval that isn't 0 < min ≤ max";
            return null;
        }
    }
}
