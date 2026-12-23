using System;
using System.Collections.Generic;
using Game.Core;
using Game.Editor.Characters;
using Game.NPC;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.NPCs
{
    /// <summary>
    /// Bakes the seven heads made for <see cref="CampCast"/>, plain and talking, and gives the talking ones the shared face
    /// settings. A head already baked is left as it is, so a rerun after an error goes on where it stopped (rebake a changed
    /// head with <c>SkinnedHeadVariantBaker.BakeOne</c>). Run it before <see cref="CampCastAssets"/>.
    /// MCP: <c>return Game.Editor.NPCs.CampCastHeads.Bake();</c>
    /// </summary>
    public static class CampCastHeads
    {
        private const string TAG = "[CampCastHeads]";
        private const string FACE = "Assets/_Game/Data/Config/FaceAnimationConfig.asset";
        internal const string TALKING = "Talking";

        [MenuItem("Tools/NPCs/1. Bake Camp Cast Heads")]
        private static void Menu() => GameLog.Info(TAG, Bake());

        public static string Bake()
        {
            if (Refusal() is string refusal) return refusal;
            var face = AssetDatabase.LoadAssetAtPath<FaceAnimationConfigSO>(FACE);
            if (face == null) return $"REFUSED: no {FACE}.";
            var absent = new List<string>();
            foreach (string head in CampCast.NewHeads)
                foreach (string name in new[] { head, head + TALKING })
                    if (AssetDatabase.LoadAssetAtPath<GameObject>($"{SkinnedHeadVariantBaker.HEADS}/{name}/Head_{name}.fbx") == null) absent.Add(name);
            if (absent.Count > 0) return $"REFUSED: no head model for {string.Join(", ", absent)} in {SkinnedHeadVariantBaker.HEADS}. Nothing was baked.";

            var report = new List<string>();
            foreach (string head in CampCast.NewHeads)
                foreach (string name in new[] { head, head + TALKING })
                {
                    HeadAppearanceSO appearance = Appearance(name);
                    if (appearance == null || appearance.Mesh == null || appearance.Material == null)
                    {
                        try { report.Add(SkinnedHeadVariantBaker.BakeOne(name)); }
                        catch (Exception e)
                        {
                            GameLog.Error(TAG, $"{name}: {e}");
                            report.Add($"FAILED {name}: {e.Message}");
                            continue;
                        }
                        appearance = Appearance(name);
                    }
                    if (appearance == null || name == head || appearance.Face != null) continue;
                    var so = new SerializedObject(appearance);
                    so.FindProperty("_face").objectReferenceValue = face;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    report.Add($"{appearance.name}: face settings");
                }
            AssetDatabase.SaveAssets();
            return report.Count == 0 ? "Every head of the cast is baked already." : string.Join("\n", report);
        }

        internal static HeadAppearanceSO Appearance(string head) => AssetDatabase.LoadAssetAtPath<HeadAppearanceSO>($"{CampCast.HEADS}/HeadAppearance_{head}.asset");

        /// <summary>Why no command of the cast may run now; null when it may.</summary>
        internal static string Refusal()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "REFUSED: stop Play first.";
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) return "REFUSED: close Prefab Mode first.";
            return EditorApplication.isCompiling ? "REFUSED: wait for the compile to end." : null;
        }
    }
}
