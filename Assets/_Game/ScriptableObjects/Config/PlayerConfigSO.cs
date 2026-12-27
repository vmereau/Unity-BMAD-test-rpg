using UnityEngine;
using UnityEngine.Serialization;

namespace Game.Player
{
    /// <summary>
    /// Tunable movement parameters for PlayerController.
    /// Assign the PlayerConfig.asset instance on the Player prefab.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerConfig", menuName = "Game/Config/Player Config")]
    public class PlayerConfigSO : ScriptableObject
    {
        [SerializeField] public float walkSpeed = 3f;
        [SerializeField] public float runSpeed = 6f;
        [Tooltip("Sneak locomotion speed. Sneak blend-tree positions sit at sneakSpeed / runSpeed — update the controller if you change either.")]
        [SerializeField] public float sneakSpeed = 1.5f;
        [SerializeField] public float rotationSpeed = 10f;
        [Tooltip("Bow aim stance: body yaw (degrees) added to the camera yaw while aiming — keeps the side-on archer " +
                 "look. BowAimCorrection turns the spine the rest of the way to the crosshair.")]
        [FormerlySerializedAs("aimBodyYawOffset")]
        [SerializeField] public float aimStanceYaw = 45f;

        [Tooltip("Height of the player's capsule while sneaking (m): what decides which low passages can be crouched through " +
                 "(PlayerCrouchBody). The sneak pose is about 1.3 m tall.")]
        [Min(0.6f)] [SerializeField] public float crouchedHeight = 1.15f;

        [Header("Jump")]
        [SerializeField] public float jumpForce = 5f;

        [Header("Steep slopes")]
        [Tooltip("Seconds on ground over the CharacterController's slope limit before he slides: short steep bumps are walked over. " +
                 "None after a jump.")]
        [Min(0f)] [SerializeField] public float slideDelay = 0.15f;
        [Tooltip("Speed (m/s) a slide starts at, down the slope. Steeper ground speeds it up.")]
        [Min(0.5f)] [SerializeField] public float slideMinSpeed = 1f;
        [Tooltip("Top speed (m/s) of a slide along the slope (a press of 1 m/s straight down comes on top).")]
        [Min(0.5f)] [SerializeField] public float slideMaxSpeed = 10f;
        [Tooltip("How fast (m/s) the player can steer sideways during a slide. Never uphill.")]
        [Min(0f)] [SerializeField] public float slideSteerSpeed = 1.5f;
        [Tooltip("Seconds of a slide that gets nowhere before he counts as standing and can jump out of the pocket that holds him.")]
        [Min(0.05f)] [SerializeField] public float slideHeldTime = 0.3f;

        [Header("Swimming")]
        [Min(0f)] [SerializeField] public float swimSpeed = 2f;
        [Tooltip("Sprint swim speed. The Swim Locomotion blend tree sits at swimSpeed / runSpeed and swimSprintSpeed / runSpeed — update the controller if you change them.")]
        [Min(0f)] [SerializeField] public float swimSprintSpeed = 3.5f;
        [Min(0f)] [SerializeField] public float swimSprintStaminaPerSecond = 8f;
        [Tooltip("Water depth at the feet (m) that starts swimming. Must be <= swimFloatDepth.")]
        [Min(0f)] [SerializeField] public float swimEnterDepth = 1.3f;
        [Tooltip("Water depth at the feet (m) below which swimming ends. Must be < swimEnterDepth.")]
        [Min(0f)] [SerializeField] public float swimExitDepth = 1.1f;
        [Tooltip("How far the feet hang below the surface while swimming (m): sets the waterline on the body.")]
        [Min(0f)] [SerializeField] public float swimFloatDepth = 1.45f;
        [Tooltip("Max speed (m/s) toward the float height, e.g. rising after a fall into the water.")]
        [Min(0.01f)] [SerializeField] public float swimRiseSpeed = 2f;
        [Tooltip("Metres swum between two stroke sounds.")]
        [Min(0.1f)] [SerializeField] public float swimStrokeDistance = 2f;

        [Header("Aggro")]
        [Tooltip("Stamina per second while running with an enemy fighting the player (base; PlayerMovementStamina applies modifiers).")]
        [Min(0f)] [SerializeField] public float aggroRunStaminaPerSecond = 8f;
        [Tooltip("Stamina per jump with an enemy fighting the player (base). Not enough → no jump.")]
        [Min(0f)] [SerializeField] public float aggroJumpStaminaCost = 15f;

        [Header("Fall Damage")]
        [Tooltip("Falls up to this height (apex to landing, metres) deal no damage.")]
        [Min(0f)] [SerializeField] public float fallSafeHeight = 11f;
        [Tooltip("Damage per metre fallen above the safe height. Ignores Defense.")]
        [Min(0f)] [SerializeField] public float fallDamagePerMetre = 4f;

        [Header("Attack")]
        [Tooltip("Turn speed toward the move input during an attack's wind-up (until its HitboxEnable event commits the swing).")]
        [Min(0f)] [SerializeField] public float attackSteerSpeed = 8f;

        [Header("Animation")]
        [Tooltip("Seconds for a full 0↔1 fade of the UpperBody layer weight (attack / dodge / reaction start and end).")]
        [Min(0.01f)] [SerializeField] public float upperBodyBlendTime = 0.15f;

        private void OnValidate()
        {
            // exit < enter <= float, or floating would end the swim and restart it every frame.
            swimEnterDepth = Mathf.Min(swimEnterDepth, swimFloatDepth);
            swimExitDepth = Mathf.Min(swimExitDepth, swimEnterDepth - 0.05f);
            slideMaxSpeed = Mathf.Max(slideMaxSpeed, slideMinSpeed);
            slideHeldTime = Mathf.Max(slideHeldTime, 0.2f / slideMinSpeed); // or a slow slide would count as held
        }
    }
}
