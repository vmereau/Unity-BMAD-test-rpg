using UnityEngine;
using UnityEngine.AI;

namespace Game.Animations
{
    /// <summary>
    /// Polymorphic seam between <c>EntityBrain</c> / <c>EntityHealth</c> and the entity's animator.
    /// Concrete subclasses: <c>MonsterAnimationDriver</c> (monsters), <c>HumanoidAIAnimationDriver</c>
    /// (humanoid AI). The Player uses <c>PlayerAnimationDriver</c> instead — Player is not
    /// AI-driven and does not flow through this hierarchy.
    /// </summary>
    public abstract class AIAnimationDriver : MonoBehaviour
    {
        public virtual void DriveLocomotion(NavMeshAgent agent) { }
        /// <summary>Walk / idle from a plain speed (m/s), for an animal that moves without a NavMesh agent (<c>Livestock</c>). Default no-op.</summary>
        public virtual void DriveSpeed(float speed) { }
        public virtual void TriggerAttack() { }
        public virtual void TriggerGetHit() { }

        /// <summary>A hit that plays the hit reaction also stops an attack still in its wind-up. Humanoids swing through it.</summary>
        public virtual bool HitCutsWindUp => false;

        /// <summary>Stance stagger; <paramref name="variant"/> picks the clip (humanoid: 0/1). Default: GetHit.</summary>
        public virtual void TriggerStagger(int variant) => TriggerGetHit();

        /// <summary>Stance broken: knocked down → getting up. Default: GetHit (no knockdown clip).</summary>
        public virtual void TriggerKnockDown() => TriggerGetHit();

        /// <summary>Recovered: drops a Stagger / KnockDown trigger that was never consumed, so it can't replay later.</summary>
        public virtual void ClearStanceReaction() { }

        /// <summary>
        /// Knocked out (true: knocked down clip held on the ground) / gets up (false: getting up clip). Only humanoids
        /// are knocked out; default no-op.
        /// </summary>
        public virtual void SetUnconscious(bool down) { }
        /// <summary>Lying asleep (<c>IsSleeping</c>, spec-npc-routine-sleep) / back up. Default: no clip (monsters).</summary>
        public virtual void SetSleeping(bool asleep) { }
        /// <summary>
        /// Monster rest (<c>IsResting</c>, spec-wolf-pair-meadow): true lies down (lie-down clip, then the rest loop), false gets
        /// up. <paramref name="instant"/> starts straight in the rest loop (scene start). False when the controller has no
        /// Resting state. Default: no clips (humanoids).
        /// </summary>
        public virtual bool SetResting(bool resting, bool instant) => false;
        /// <summary>Straight into the run at <paramref name="speed"/>, from rest or warning alike: an animal that bolts has no time to get up first.</summary>
        public virtual void Bolt(float speed) => DriveSpeed(speed);
        /// <summary>
        /// Loops the Base activity state <paramref name="stateHash"/> (work, sit — spec-npc-activities-seats); 0 = none (back to
        /// locomotion). Call every frame while it holds. False when the state is missing. Default: no clips (monsters).
        /// </summary>
        public virtual bool SetActivity(int stateHash, float blendTime) => false;
        /// <summary>
        /// Shows a ladder climb pose (spec-climbable-ladders-arrival-towers); call every frame of the climb. False when the
        /// clips are missing. Default: no clips (monsters never climb).
        /// </summary>
        public virtual bool PlayClimb(Game.World.LadderPose pose) => false;
        /// <summary>Ends the climb pose. Default no-op.</summary>
        public virtual void StopClimb() { }
        /// <summary>Knocked off a ladder: shows the fall until false. Default no-op.</summary>
        public virtual void SetFalling(bool falling) { }
        /// <summary>True while Base plays the activity state last asked for. Default false.</summary>
        public virtual bool IsInActivity => false;
        /// <summary>
        /// Execute stomp (<c>IsExecuting</c>, the shared <c>Execute</c> state) — an NPC finishing off the downed player
        /// (spec-murder-fight). Default: no clip (monsters).
        /// </summary>
        public virtual void SetExecuting(bool executing) { }
        /// <summary>
        /// Guard up / down (<c>IsBlocking</c>, spec-ai-npc-blocking); <paramref name="shieldInHand"/> picks the shield guard
        /// clip on a raise (spec-one-hand-braced-block). Default: no block animation (monsters).
        /// </summary>
        public virtual void SetBlocking(bool blocking, bool shieldInHand) { }
        /// <summary>Potion drink on / off (<c>IsDrinking</c>, spec-potion-drink-animation). Default: no clip (monsters).</summary>
        public virtual void SetDrinking(bool drinking) { }
        /// <summary>Bow aim on / off (<c>IsAiming</c>, spec-ai-ranged-combat-style). Default: no bow states (monsters).</summary>
        public virtual void SetAiming(bool aiming) { }
        /// <summary>Releases the nocked arrow (<c>BowFire</c>: BowAim → BowFire → BowDrawArrow). Default no-op.</summary>
        public virtual void TriggerBowFire() { }
        /// <summary>Drops a pending <c>BowFire</c> trigger so it can't replay on the next aim. Default no-op.</summary>
        public virtual void ClearBowFire() { }
        /// <summary>Picks something up from the ground (knockout loot). Only humanoids have the clip; default no-op.</summary>
        public virtual void TriggerPickUp() { }

        /// <summary>Drops a pending pick-up and blends a playing one out (loot cancelled). Default no-op.</summary>
        public virtual void CancelPickUp() { }

        /// <summary>The pick-up clip is playing (or blending in). Default false — callers fall back to a timeout.</summary>
        public virtual bool IsPickingUp => false;
        /// <summary>
        /// This NPC is (not) the one talking to the player, and the flat way to them (zero = unknown): the gesture of the line on screen
        /// follows (spec-dialogue-talking-gestures). Pushed every frame. Default no-op (monsters don't talk).
        /// </summary>
        public virtual void SetSpeaking(bool speaking, Vector3 toPlayer) { }

        /// <summary>
        /// Plays a crowd clip (UpperBody state <paramref name="stateHash"/>, spec-arena-fights-7-crowd) over the idle, fading
        /// in and out over <paramref name="blendTime"/>. False when the body is busy (fight, action, talk) or has no such state.
        /// </summary>
        public virtual bool PlayCrowdClip(int stateHash, float blendTime) => false;

        /// <summary>
        /// Asked every frame while this NPC should face a point <paramref name="angle"/> degrees to its right (- = left):
        /// steps there (spec-dialogue-turn-in-place). True = turn the root by <paramref name="yaw"/> degrees this frame and no
        /// more; not asking any longer ends the turn. <paramref name="tracking"/>: the point moves about, so it stands still
        /// until the point is well off its facing. Default false: no turn clips (monsters), the caller turns the root.
        /// </summary>
        public virtual bool TryTurnInPlace(float angle, bool tracking, out float yaw)
        {
            yaw = 0f;
            return false;
        }

        /// <summary>It should face something else now: a running turn blends out, the next request starts anew. Default no-op.</summary>
        public virtual void EndTurn() { }

        /// <summary>A turn clip leads the root right now: nothing else may move or turn it. Default false.</summary>
        public virtual bool IsTurning => false;
        public virtual void TriggerDeath() { }
        public virtual void EnableRagdoll() { }
        public virtual void SetWarning(bool active) { }
        public virtual void SetInCombat(bool active) { }

        /// <summary>
        /// Plays the draw (true) / sheathe (false) clip at <paramref name="speed"/>; the clip's <c>WeaponSwap</c> event moves
        /// the weapon visual. Only humanoids have the clips; default no-op.
        /// </summary>
        public virtual void TriggerWeaponSwitch(bool draw, float speed) { }

        /// <summary>Drops a pending draw / sheathe trigger so it can't replay later. Default no-op.</summary>
        public virtual void ClearWeaponSwitch() { }

        /// <summary>Highest combo step this driver can play (1 = single attacks only).</summary>
        public virtual int MaxComboSteps => 1;

        /// <summary>Plays combo step 2..<see cref="MaxComboSteps"/>; step 1 is <see cref="TriggerAttack"/>.</summary>
        public virtual void TriggerComboStep(int step) { }

        /// <summary>Plays the kick (humanoids, <c>Kick_State</c>); other drivers have none. Clears pending attack triggers.</summary>
        public virtual void TriggerKick() { }

        /// <summary>
        /// Speed of the attack states (spec-npc-heavy-blow-tells: a finisher's slow wind-up); 1 = as authored. Not the kick, which
        /// has no speed parameter. False = this animator has no attack speed (default: monsters), its clips play as authored.
        /// </summary>
        public virtual bool SetAttackSpeed(float speed) => false;

        /// <summary>Drops any queued attack/combo trigger so an ended attack can't replay later.</summary>
        public virtual void CancelAttack() { }
    }
}
