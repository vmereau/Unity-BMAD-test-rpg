using Game.Core;
using Game.Progression;
using Game.UI;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// The kick's HUD cooldown (spec-hud-kick-cooldown-icon): learned = <c>PlayerSkills.HasSkill(kickSkillId)</c>,
    /// remaining = <see cref="PlayerCombat.KickCooldownRemaining"/> (attack clock, hit-stop aware), duration =
    /// <c>CombatConfigSO.kickCooldown</c>. On the <c>Player.prefab</c> GameObject that holds <see cref="PlayerCombat"/>;
    /// added and wired by <c>HudSlateLayoutBuilder</c>.
    /// </summary>
    public class KickCooldownSource : AbilityCooldownSource
    {
        private const string TAG = "[Combat]";

        [SerializeField] private PlayerCombat _combat;
        [SerializeField] private PlayerSkills _skills;
        [SerializeField] private CombatConfigSO _config;

        private void Awake()
        {
            if (_combat == null) _combat = GetComponent<PlayerCombat>();
            if (_skills == null) _skills = GetComponentInParent<PlayerSkills>();
            if (_combat == null || _skills == null || _config == null)
                GameLog.Warn(TAG, "KickCooldownSource: PlayerCombat, PlayerSkills or CombatConfigSO missing — the kick slot stays hidden");
        }

        public override bool IsUnlocked =>
            _combat != null && _skills != null && _config != null && _skills.HasSkill(_config.kickSkillId);

        public override float CooldownRemaining => _combat != null ? _combat.KickCooldownRemaining : 0f;

        public override float CooldownDuration => _config != null ? _config.kickCooldown : 0f;
    }
}
