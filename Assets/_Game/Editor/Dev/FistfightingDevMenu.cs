using Game.Combat;
using Game.Core;
using Game.Progression;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Play-mode commands for the Fistfighting tiers and the quicker-punch trial (spec-arena-fights-2-fistfighting):
    /// learn Beginner / Expert (Expert grants Beginner too), and pick the unarmed speed mode. The mode is written to
    /// <c>Data/Config/CombatConfig.asset</c> (it applies from the next punch and stays after Play, like any config edit).
    /// </summary>
    public static class FistfightingDevMenu
    {
        private const string TAG = "[Combat]";
        private const string ROOT = "Tools/Combat/Dev/";
        private const string LEARN_BEGINNER = ROOT + "Learn Fistfighting Beginner";
        private const string LEARN_EXPERT = ROOT + "Learn Fistfighting Expert";
        private const string SPEED_OFF = ROOT + "Punch Speed/Off";
        private const string SPEED_RECOVERY = ROOT + "Punch Speed/Recovery (wind-up and recovery faster)";
        private const string SPEED_CLIP = ROOT + "Punch Speed/Clip (whole punch faster)";
        private const string BEGINNER_PATH = "Assets/_Game/Data/Skills/Combat/Skill_Fistfighting_Beginner.asset";
        private const string EXPERT_PATH = "Assets/_Game/Data/Skills/Combat/Skill_Fistfighting_Expert.asset";
        private const string CONFIG_PATH = "Assets/_Game/Data/Config/CombatConfig.asset";

        [MenuItem(LEARN_BEGINNER)]
        private static void LearnBeginner() => Learn(BEGINNER_PATH);

        [MenuItem(LEARN_EXPERT)]
        private static void LearnExpert()
        {
            Learn(BEGINNER_PATH);
            Learn(EXPERT_PATH);
        }

        private static void Learn(string path)
        {
            var skill = AssetDatabase.LoadAssetAtPath<SkillSO>(path);
            var skills = Object.FindFirstObjectByType<PlayerSkills>();
            if (skill == null || skills == null)
            {
                GameLog.Warn(TAG, $"Learn Fistfighting: {(skill == null ? path + " missing" : "no PlayerSkills in the scene")}");
                return;
            }
            bool granted = skills.GrantSkillSilently(skill);
            GameLog.Info(TAG, granted ? $"{skill.displayName} learned (dev)" : $"{skill.displayName} already learned");
        }

        [MenuItem(SPEED_OFF)]
        private static void SpeedOff() => SetMode(UnarmedSpeedMode.Off);

        [MenuItem(SPEED_RECOVERY)]
        private static void SpeedRecovery() => SetMode(UnarmedSpeedMode.Recovery);

        [MenuItem(SPEED_CLIP)]
        private static void SpeedClip() => SetMode(UnarmedSpeedMode.Clip);

        private static void SetMode(UnarmedSpeedMode mode)
        {
            var config = AssetDatabase.LoadAssetAtPath<CombatConfigSO>(CONFIG_PATH);
            if (config == null)
            {
                GameLog.Warn(TAG, $"Punch Speed: {CONFIG_PATH} missing");
                return;
            }
            Undo.RecordObject(config, "Punch Speed");
            config.unarmedSpeedMode = mode;
            EditorUtility.SetDirty(config);
            GameLog.Info(TAG, $"Punch speed mode: {mode} (recovery x{config.unarmedRecoverySpeed}, clip x{config.unarmedClipSpeed})");
        }

        [MenuItem(SPEED_OFF, true)]
        private static bool ValidateOff() => Check(SPEED_OFF, UnarmedSpeedMode.Off);

        [MenuItem(SPEED_RECOVERY, true)]
        private static bool ValidateRecovery() => Check(SPEED_RECOVERY, UnarmedSpeedMode.Recovery);

        [MenuItem(SPEED_CLIP, true)]
        private static bool ValidateClip() => Check(SPEED_CLIP, UnarmedSpeedMode.Clip);

        private static bool Check(string item, UnarmedSpeedMode mode)
        {
            var config = AssetDatabase.LoadAssetAtPath<CombatConfigSO>(CONFIG_PATH);
            Menu.SetChecked(item, config != null && config.unarmedSpeedMode == mode);
            return config != null;
        }

        [MenuItem(LEARN_BEGINNER, true)]
        [MenuItem(LEARN_EXPERT, true)]
        private static bool InPlayMode() => Application.isPlaying;
    }
}
