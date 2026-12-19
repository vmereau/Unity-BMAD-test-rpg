using Game.Core;
using UnityEngine;

namespace Game.AI
{
    /// <summary>
    /// Receives attack-clip Animation Events for AI entities and routes them to
    /// <see cref="EntityMeleeAttacker"/>. Must sit on the <b>Animator's GameObject</b> (for monsters:
    /// <c>CreatureVisual</c>, not the entity root) — Unity only delivers events there.
    /// Separate from the player's <c>AnimationEventReceiver</c> so <c>HitboxEnable(string)</c> never
    /// clashes with the player's parameterless overload. An event with no string parameter delivers
    /// <c>""</c> → all hitboxes.
    /// </summary>
    public class EntityAnimationEventReceiver : MonoBehaviour, Game.Combat.IBowNockListener
    {
        private const string TAG = "[AI]";

        [Tooltip("Auto-resolved from the parents if null.")]
        [SerializeField] private EntityMeleeAttacker _attacker;

        private NpcArmament _armament; // optional (equipped NPCs) — resolved from the parents
        private EntityArcher _archer;  // optional (NPC archers) — resolved from the parents

        private void Awake()
        {
            _armament = GetComponentInParent<NpcArmament>();
            _archer = GetComponentInParent<EntityArcher>();
            if (_attacker == null) _attacker = GetComponentInParent<EntityMeleeAttacker>();
            if (_attacker == null)
                GameLog.Warn(TAG, $"{gameObject.name}: no EntityMeleeAttacker in parents — hitbox events will be no-ops");
        }

        // Called from attack clips at the frame the hit window opens. Empty id = all hitboxes.
        public void HitboxEnable(string id)
        {
            if (_attacker == null) return;
            _attacker.OpenWindow(id);
        }

        // Called from attack clips at the frame the hit window closes. Empty id = all hitboxes.
        public void HitboxDisable(string id)
        {
            if (_attacker == null) return;
            _attacker.CloseWindow(id);
        }

        // Called by SMB_EntityAttackState.OnStateEnter — counts the active attack state and starts its step (0 = none).
        public void NotifyAttackEntered(int attackIndex)
        {
            if (_attacker == null) return;
            _attacker.NotifyAttackStateEntered(attackIndex);
        }

        // Called by SMB_EntityAttackState.OnStateExit — the attack ends (all windows closed) once the last
        // active attack state exits: normal end, GetHit interrupt, death. Combo crossfades keep it alive.
        public void NotifyAttackExited()
        {
            if (_attacker == null) return;
            _attacker.NotifyAttackStateExited();
        }

        // Called from attack clips when the next combo step may be requested (humanoid combos).
        public void ComboWindowOpen()
        {
            if (_attacker == null) return;
            _attacker.OnComboWindowOpen();
        }

        // Player attack clips also fire this — no-op (the next step is requested on open).
        public void ComboWindowClose() { }

        // Execute stomp clip (shared with the player, spec-murder-fight): the foot lands / the clip ends. Only a brain
        // executing the downed player acts on them; otherwise no-ops.
        public void ExecuteImpact()
        {
            if (ResolveBrain() != null) _brain.OnExecuteImpact();
        }

        public void ExecuteEnd()
        {
            if (ResolveBrain() != null) _brain.OnExecuteEnd();
        }

        private EntityBrain _brain;
        private bool _brainResolved;

        private EntityBrain ResolveBrain()
        {
            if (!_brainResolved)
            {
                _brainResolved = true;
                _brain = GetComponentInParent<EntityBrain>();
            }
            return _brain;
        }

        // SMB_BowAimState enter: the NPC archer's arrow is nocked (spec-ai-ranged-combat-style). No archer → no-op.
        public void NotifyBowAimEntered()
        {
            if (_archer != null) _archer.OnBowAimEntered();
        }

        private const string DRAW_STATE = "Draw_State";
        private const string SHEATHE_STATE = "Sheathe_State";

        // Draw / sheathe clips: the hand reached the hilt / sheath — the weapon visual moves now. No armament → no-op.
        // The firing state tells draw from sheathe, so a reversed switch ignores the old clip's event.
        public void WeaponSwap(AnimationEvent evt)
        {
            if (_armament == null) return;
            bool? fromDraw = null;
            if (evt != null)
            {
                if (evt.animatorStateInfo.IsName(DRAW_STATE)) fromDraw = true;
                else if (evt.animatorStateInfo.IsName(SHEATHE_STATE)) fromDraw = false;
            }
            _armament.CompleteWeaponSwitch(fromDraw);
        }
    }
}
