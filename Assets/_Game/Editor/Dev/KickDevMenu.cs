using Game.AI;
using Game.Core;
using Game.Progression;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Play-mode test commands for the kick (spec-arena-fights-1-kick):
    /// <c>Tools/Combat/Dev/Learn Kick</c> grants <c>Data/Skills/Combat/Skill_Kick</c> to the player;
    /// <c>Tools/Combat/Dev/Selected NPC Kicks</c> makes the selected NPC kick its current target (it must be fighting).
    /// </summary>
    public static class KickDevMenu
    {
        private const string TAG = "[Combat]";
        private const string LEARN = "Tools/Combat/Dev/Learn Kick";
        private const string NPC_KICK = "Tools/Combat/Dev/Selected NPC Kicks";
        private const string SKILL_PATH = "Assets/_Game/Data/Skills/Combat/Skill_Kick.asset";

        [MenuItem(LEARN)]
        private static void LearnKick()
        {
            var skill = AssetDatabase.LoadAssetAtPath<SkillSO>(SKILL_PATH);
            var skills = Object.FindFirstObjectByType<PlayerSkills>();
            if (skill == null || skills == null)
            {
                GameLog.Warn(TAG, $"Learn Kick: {(skill == null ? SKILL_PATH + " missing" : "no PlayerSkills in the scene")}");
                return;
            }
            bool granted = skills.GrantSkillSilently(skill);
            GameLog.Info(TAG, granted ? "Kick learned (dev)" : "Kick already learned");
        }

        [MenuItem(NPC_KICK)]
        private static void SelectedNpcKicks()
        {
            var go = Selection.activeGameObject;
            var brain = go != null ? go.GetComponentInParent<EntityBrain>() : null;
            if (brain == null)
            {
                GameLog.Warn(TAG, "Selected NPC Kicks: select an NPC (a GameObject with an EntityBrain)");
                return;
            }
            if (!brain.TryKick())
                GameLog.Warn(TAG, $"{brain.name} can't kick now — it must be fighting, in attack range, free (no swing, " +
                                  "guard, drink or stance reaction) and in melee mode");
        }

        [MenuItem(LEARN, true)]
        [MenuItem(NPC_KICK, true)]
        private static bool InPlayMode() => Application.isPlaying;
    }
}
