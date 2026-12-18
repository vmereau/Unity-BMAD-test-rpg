using Game.AI;
using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Test commands for the fighter tiers (spec-arena-fights-3-fighter-ai). <c>Tools/Combat/Dev/Sandbox Fighter/&lt;tier&gt;</c>
    /// gives the Sandbox's dev NPC (<c>Data/NPCs/SandboxFighter</c>) a tier's style and combo length (Untrained 2, Trained 3,
    /// Expert 4) — an asset edit, works in and out of play (tactics read the style every tick); leave it on Expert.
    /// <c>Tools/Combat/Dev/Selected NPC Brawls Player</c> starts a solo fists brawl between the selected NPC and the player (play
    /// mode).
    /// </summary>
    public static class FighterDevMenu
    {
        private const string TAG = "[Combat]";
        private const string ROOT = "Tools/Combat/Dev/Sandbox Fighter/";
        private const string BRAWL = "Tools/Combat/Dev/Selected NPC Brawls Player";
        private const string FIGHTER_PATH = "Assets/_Game/Data/NPCs/SandboxFighter/NPC_SandboxFighter.asset";
        private const string STYLE_DIR = "Assets/_Game/Data/Entities/CombatStyles/";

        [MenuItem(ROOT + "Untrained")]
        private static void Untrained() => SetTier("CombatStyle_Untrained", 2);

        [MenuItem(ROOT + "Trained")]
        private static void Trained() => SetTier("CombatStyle_Trained", 3);

        [MenuItem(ROOT + "Expert")]
        private static void Expert() => SetTier("CombatStyle_Expert", 4);

        private static void SetTier(string styleName, int comboHitsMax)
        {
            var fighter = AssetDatabase.LoadMainAssetAtPath(FIGHTER_PATH);
            var style = AssetDatabase.LoadAssetAtPath<CombatStyleSO>(STYLE_DIR + styleName + ".asset");
            if (fighter == null || style == null)
            {
                GameLog.Warn(TAG, $"Sandbox Fighter tier: {(fighter == null ? FIGHTER_PATH : STYLE_DIR + styleName)} missing");
                return;
            }
            var so = new SerializedObject(fighter);
            SerializedProperty styleProp = so.FindProperty("_combatStyle");
            SerializedProperty minProp = so.FindProperty("_comboHitsMin");
            SerializedProperty maxProp = so.FindProperty("_comboHitsMax");
            if (styleProp == null || minProp == null || maxProp == null)
            {
                GameLog.Warn(TAG, "Sandbox Fighter tier: NPCEntity fields renamed (_combatStyle / _comboHitsMin / _comboHitsMax) — update FighterDevMenu");
                return;
            }
            styleProp.objectReferenceValue = style;
            minProp.intValue = Mathf.Min(2, comboHitsMax);
            maxProp.intValue = comboHitsMax;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(fighter);
            AssetDatabase.SaveAssetIfDirty(fighter);
            GameLog.Info(TAG, $"Sandbox Fighter → {styleName}, combo up to {comboHitsMax}");
        }

        [MenuItem(BRAWL)]
        private static void SelectedNpcBrawlsPlayer()
        {
            var go = Selection.activeGameObject;
            var brain = go != null ? go.GetComponentInParent<EntityBrain>() : null;
            FactionMember player = null;
            foreach (var member in Object.FindObjectsByType<FactionMember>(FindObjectsSortMode.None))
                if (member.IsPlayer) { player = member; break; }
            if (brain == null || player == null)
            {
                GameLog.Warn(TAG, $"Brawl: {(brain == null ? "select an NPC (a GameObject with an EntityBrain)" : "no player")}");
                return;
            }
            if (!brain.StartBrawl(player, useFists: true, solo: true))
                GameLog.Warn(TAG, $"{brain.name} can't brawl now (down, dead, passive or already unable to fight)");
        }

        [MenuItem(BRAWL, true)]
        private static bool InPlayMode() => Application.isPlaying;
    }
}
